using DbptcSpms.Api.Common;
using DbptcSpms.Api.Domain.Enums;
using DbptcSpms.Api.DTOs;
using DbptcSpms.Api.Services.Reporting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DbptcSpms.Api.Controllers;

[ApiController]
[Route("api/reports")]
[Authorize]
public sealed class ReportsController(ReportService reportService, PdfReportService pdfReportService) : ControllerBase
{
    [HttpGet("dashboard")]
    public async Task<ActionResult<ApiResponse<DashboardSummaryResponse>>> GetDashboard(CancellationToken ct)
    {
        var result = await reportService.GetDashboardAsync(ct);
        return Ok(ApiResponse<DashboardSummaryResponse>.Ok(result));
    }

    [HttpGet("store-inventory")]
    [Authorize(Roles = $"{nameof(Role.STORE_OFFICER)},{nameof(Role.FINANCE_OFFICER)},{nameof(Role.DEAN)}")]
    public async Task<ActionResult<ApiResponse<StoreInventoryReportResponse>>> GetStoreInventoryReport(
        [FromQuery] bool? lowStockOnly,
        CancellationToken ct)
    {
        var result = await reportService.GetStoreInventoryReportAsync(lowStockOnly, ct);
        return Ok(ApiResponse<StoreInventoryReportResponse>.Ok(result));
    }

    [HttpGet("financial")]
    [Authorize(Roles = $"{nameof(Role.FINANCE_OFFICER)},{nameof(Role.DEAN)}")]
    public async Task<ActionResult<ApiResponse<FinancialReportResponse>>> GetFinancialReport(
        [FromQuery] DateOnly? fromDate,
        [FromQuery] DateOnly? toDate,
        [FromQuery] int? fiscalYear,
        CancellationToken ct)
    {
        var result = await reportService.GetFinancialReportAsync(fromDate, toDate, fiscalYear, ct);
        return Ok(ApiResponse<FinancialReportResponse>.Ok(result));
    }

    [HttpGet("department-property")]
    [Authorize(Roles = $"{nameof(Role.DEPARTMENT_HEAD)},{nameof(Role.DEAN)},{nameof(Role.STORE_OFFICER)}")]
    public async Task<ActionResult<ApiResponse<DepartmentPropertyReportResponse>>> GetDepartmentPropertyReport(
        [FromQuery] long? departmentId,
        CancellationToken ct)
    {
        var result = await reportService.GetDepartmentPropertyReportAsync(departmentId, ct);
        return Ok(ApiResponse<DepartmentPropertyReportResponse>.Ok(result));
    }

    [HttpGet("disposals")]
    [Authorize(Roles = $"{nameof(Role.DEAN)},{nameof(Role.TECHNICAL_COMMITTEE)},{nameof(Role.STORE_OFFICER)},{nameof(Role.FINANCE_OFFICER)}")]
    public async Task<ActionResult<ApiResponse<DisposalReportResponse>>> GetDisposalReport(CancellationToken ct)
    {
        var result = await reportService.GetDisposalReportAsync(ct);
        return Ok(ApiResponse<DisposalReportResponse>.Ok(result));
    }

    [HttpGet("monthly-consumption")]
    [Authorize(Roles = $"{nameof(Role.DEAN)},{nameof(Role.FINANCE_OFFICER)},{nameof(Role.STORE_OFFICER)},{nameof(Role.DEPARTMENT_HEAD)}")]
    public async Task<ActionResult<ApiResponse<MonthlyConsumptionReportResponse>>> GetMonthlyConsumptionReport(
        [FromQuery] int? year,
        [FromQuery] int? month,
        CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var result = await reportService.GetMonthlyConsumptionReportAsync(year ?? now.Year, month ?? now.Month, ct);
        return Ok(ApiResponse<MonthlyConsumptionReportResponse>.Ok(result));
    }

    [HttpGet("pdf/store-inventory")]
    [Authorize(Roles = $"{nameof(Role.STORE_OFFICER)},{nameof(Role.FINANCE_OFFICER)},{nameof(Role.DEAN)}")]
    public async Task<IActionResult> DownloadStoreInventoryPdf([FromQuery] bool? lowStockOnly, CancellationToken ct)
    {
        var bytes = await pdfReportService.GenerateStoreInventoryPdfAsync(lowStockOnly, ct);
        return File(bytes, "application/pdf", "store-inventory-report.pdf");
    }

    [HttpGet("pdf/financial")]
    [Authorize(Roles = $"{nameof(Role.FINANCE_OFFICER)},{nameof(Role.DEAN)}")]
    public async Task<IActionResult> DownloadFinancialPdf(
        [FromQuery] DateOnly? fromDate,
        [FromQuery] DateOnly? toDate,
        [FromQuery] int? fiscalYear,
        CancellationToken ct)
    {
        var bytes = await pdfReportService.GenerateFinancialPdfAsync(fromDate, toDate, fiscalYear, ct);
        return File(bytes, "application/pdf", "financial-summary-report.pdf");
    }

    [HttpGet("pdf/disposals")]
    [Authorize(Roles = $"{nameof(Role.DEAN)},{nameof(Role.TECHNICAL_COMMITTEE)},{nameof(Role.STORE_OFFICER)}")]
    public async Task<IActionResult> DownloadDisposalPdf(CancellationToken ct)
    {
        var bytes = await pdfReportService.GenerateDisposalPdfAsync(ct);
        return File(bytes, "application/pdf", "disposal-report.pdf");
    }

    [HttpGet("pdf/monthly-consumption")]
    [Authorize(Roles = $"{nameof(Role.DEAN)},{nameof(Role.FINANCE_OFFICER)},{nameof(Role.STORE_OFFICER)},{nameof(Role.DEPARTMENT_HEAD)}")]
    public async Task<IActionResult> DownloadMonthlyConsumptionPdf(
        [FromQuery] int? year,
        [FromQuery] int? month,
        CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        int y = year ?? now.Year;
        int m = month ?? now.Month;
        var bytes = await pdfReportService.GenerateMonthlyConsumptionPdfAsync(y, m, ct);
        return File(bytes, "application/pdf", $"monthly-consumption-{y}-{m:D2}.pdf");
    }
}
