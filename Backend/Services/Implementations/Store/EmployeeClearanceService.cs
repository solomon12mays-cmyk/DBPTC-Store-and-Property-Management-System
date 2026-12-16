using DbptcSpms.Api.Common;
using DbptcSpms.Api.Data;
using DbptcSpms.Api.Domain.Entities;
using DbptcSpms.Api.Domain.Enums;
using DbptcSpms.Api.DTOs;
using DbptcSpms.Api.Exceptions;
using DbptcSpms.Api.Mappers;
using DbptcSpms.Api.Security;
using DbptcSpms.Api.Services.System;
using Microsoft.EntityFrameworkCore;

namespace DbptcSpms.Api.Services.Store;

public sealed class EmployeeClearanceService(
    AppDbContext dbContext,
    CurrentUserService currentUserService,
    AuditLogService auditLogService,
    NotificationService notificationService)
{
    public async Task<EmployeeUserCardResponse> GetEmployeeUserCardAsync(long employeeId, CancellationToken ct = default)
    {
        var employee = await dbContext.Users
            .AsNoTracking()
            .Include(u => u.Department)
            .FirstOrDefaultAsync(u => u.Id == employeeId, ct)
            ?? throw new ResourceNotFoundException("User", employeeId);

        if (currentUserService.UserRole == Role.DEPARTMENT_HEAD
            && currentUserService.DepartmentId != employee.DepartmentId)
        {
            throw new UnauthorizedActionException("Department Head may only view employee user cards in their department");
        }
        if (currentUserService.UserRole is Role.SHOP_ASSISTANT or Role.STREAM or Role.TECHNICAL_COMMITTEE
            && currentUserService.UserId != employee.Id)
        {
            throw new UnauthorizedActionException("You may only view your own employee user card");
        }

        var activeAssets = await dbContext.Assets
            .AsNoTracking()
            .Include(a => a.Item)
            .Include(a => a.Shelf)
            .Include(a => a.CurrentHolder)
            .Include(a => a.CurrentDepartment)
            .Include(a => a.CurrentStream)
            .Where(a => a.CurrentHolderId == employeeId && a.Status == AssetStatus.ASSIGNED)
            .OrderBy(a => a.AssetTag)
            .ToListAsync(ct);

        var unsettledComps = await dbContext.CompensationRecords
            .AsNoTracking()
            .Include(c => c.Asset)
            .Include(c => c.ResponsibleUser)
            .Where(c => c.ResponsibleUserId == employeeId
                && (c.Status == CompensationStatus.ASSESSED || c.Status == CompensationStatus.PARTIALLY_PAID))
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync(ct);

        decimal unsettledAmount = unsettledComps.Sum(c => Math.Max(0m, c.AssessedAmount - c.PaidAmount));

        return new EmployeeUserCardResponse(
            employee.Id,
            employee.Username,
            employee.FullName,
            employee.Role,
            employee.DepartmentId,
            employee.Department?.Code,
            activeAssets.Count,
            unsettledAmount,
            activeAssets.Select(AssetMapper.ToAssetResponse).ToList(),
            unsettledComps.Select(AssetMapper.ToCompensationResponse).ToList());
    }

    public async Task<EmployeeClearanceResponse> InitiateOrVerifyClearanceAsync(
        long employeeId,
        CreateEmployeeClearanceRequest? request,
        CancellationToken ct = default)
    {
        var storeOfficer = await currentUserService.GetCurrentUserAsync(ct);
        if (storeOfficer.Role != Role.STORE_OFFICER)
        {
            throw new UnauthorizedActionException("Only the Store Officer may verify and issue employee clearance");
        }

        var employee = await dbContext.Users
            .Include(u => u.Department)
            .FirstOrDefaultAsync(u => u.Id == employeeId, ct)
            ?? throw new ResourceNotFoundException("User", employeeId);

        var (unreturnedCount, unsettledAmount) = await ComputeEmployeeLiabilitiesAsync(employeeId, ct);
        bool isClear = unreturnedCount == 0 && unsettledAmount == 0m;

        var clearance = new EmployeeClearance
        {
            ClearanceNumber = $"CLR-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}",
            EmployeeId = employee.Id,
            Employee = employee,
            DepartmentId = employee.DepartmentId,
            Department = employee.Department,
            VerifiedById = storeOfficer.Id,
            VerifiedBy = storeOfficer,
            UnreturnedAssetsCount = unreturnedCount,
            UnsettledCompensationAmount = unsettledAmount,
            Status = isClear ? ClearanceStatus.CLEARED : ClearanceStatus.BLOCKED,
            ClearedAt = isClear ? DateTimeOffset.UtcNow : null,
            Remarks = request?.Remarks?.Trim()
                ?? (isClear
                    ? "All assigned property returned and obligations settled."
                    : $"Blocked: {unreturnedCount} unreturned asset(s), unsettled compensation: {unsettledAmount}")
        };

        dbContext.EmployeeClearances.Add(clearance);
        notificationService.QueueForUser(
            employee.Id,
            $"Employee Clearance {clearance.Status}",
            $"Your store clearance {clearance.ClearanceNumber} status is {clearance.Status}.",
            NotificationType.ASSET_EVENT,
            "EmployeeClearance",
            null);

        await dbContext.SaveChangesAsync(ct);
        await auditLogService.RecordAsync(storeOfficer, $"EMPLOYEE_CLEARANCE_{clearance.Status}", "EmployeeClearance", clearance.Id,
            new { employee = employee.Username, unreturnedCount, unsettledAmount }, ct);

        return ExpansionMapper.ToClearanceResponse(clearance);
    }

    public async Task<EmployeeClearanceResponse> ReverifyClearanceAsync(long clearanceId, CancellationToken ct = default)
    {
        var storeOfficer = await currentUserService.GetCurrentUserAsync(ct);
        if (storeOfficer.Role != Role.STORE_OFFICER)
        {
            throw new UnauthorizedActionException("Only the Store Officer may re-verify employee clearance");
        }

        var clearance = await FindEntityAsync(clearanceId, ct);
        if (clearance.Status == ClearanceStatus.CLEARED)
        {
            return ExpansionMapper.ToClearanceResponse(clearance);
        }

        var (unreturnedCount, unsettledAmount) = await ComputeEmployeeLiabilitiesAsync(clearance.EmployeeId, ct);
        bool isClear = unreturnedCount == 0 && unsettledAmount == 0m;

        clearance.UnreturnedAssetsCount = unreturnedCount;
        clearance.UnsettledCompensationAmount = unsettledAmount;
        clearance.VerifiedById = storeOfficer.Id;
        clearance.VerifiedBy = storeOfficer;
        clearance.Status = isClear ? ClearanceStatus.CLEARED : ClearanceStatus.BLOCKED;
        clearance.ClearedAt = isClear ? DateTimeOffset.UtcNow : null;
        if (isClear)
        {
            clearance.Remarks = "Re-verified and cleared after property return/settlement.";
        }

        await dbContext.SaveChangesAsync(ct);
        await auditLogService.RecordAsync(storeOfficer, $"EMPLOYEE_CLEARANCE_{clearance.Status}", "EmployeeClearance", clearance.Id,
            new { unreturnedCount, unsettledAmount }, ct);

        return ExpansionMapper.ToClearanceResponse(clearance);
    }

    public async Task<PageResponse<EmployeeClearanceResponse>> SearchAsync(
        ClearanceStatus? status,
        long? employeeId,
        int page,
        int size,
        CancellationToken ct = default)
    {
        var query = dbContext.EmployeeClearances
            .AsNoTracking()
            .Include(c => c.Employee)
            .Include(c => c.Department)
            .Include(c => c.VerifiedBy)
            .AsQueryable();

        if (currentUserService.UserRole is Role.SHOP_ASSISTANT or Role.STREAM or Role.TECHNICAL_COMMITTEE)
        {
            query = query.Where(c => c.EmployeeId == currentUserService.UserId);
        }
        else if (employeeId.HasValue)
        {
            query = query.Where(c => c.EmployeeId == employeeId.Value);
        }

        if (status.HasValue)
        {
            query = query.Where(c => c.Status == status.Value);
        }

        var total = await query.LongCountAsync(ct);
        var items = await query.OrderByDescending(c => c.CreatedAt).Skip(page * size).Take(size).ToListAsync(ct);
        return PageResponse<EmployeeClearanceResponse>.From(
            items.Select(ExpansionMapper.ToClearanceResponse).ToList(), page, size, total);
    }

    private async Task<(int UnreturnedAssetsCount, decimal UnsettledCompensationAmount)> ComputeEmployeeLiabilitiesAsync(
        long employeeId,
        CancellationToken ct)
    {
        int unreturnedCount = await dbContext.Assets
            .CountAsync(a => a.CurrentHolderId == employeeId && a.Status == AssetStatus.ASSIGNED, ct);

        var comps = await dbContext.CompensationRecords
            .Where(c => c.ResponsibleUserId == employeeId
                && (c.Status == CompensationStatus.ASSESSED || c.Status == CompensationStatus.PARTIALLY_PAID))
            .Select(c => new { c.AssessedAmount, c.PaidAmount })
            .ToListAsync(ct);

        decimal unsettled = comps.Sum(c => Math.Max(0m, c.AssessedAmount - c.PaidAmount));
        return (unreturnedCount, unsettled);
    }

    private async Task<EmployeeClearance> FindEntityAsync(long id, CancellationToken ct) =>
        await dbContext.EmployeeClearances
            .Include(c => c.Employee)
            .Include(c => c.Department)
            .Include(c => c.VerifiedBy)
            .FirstOrDefaultAsync(c => c.Id == id, ct)
        ?? throw new ResourceNotFoundException("EmployeeClearance", id);
}
