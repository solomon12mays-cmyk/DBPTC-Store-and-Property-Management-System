using DbptcSpms.Api.Data;
using DbptcSpms.Api.Domain.Entities;
using DbptcSpms.Api.DTOs;
using DbptcSpms.Api.Exceptions;
using DbptcSpms.Api.Security;
using DbptcSpms.Api.Services.System;
using Microsoft.EntityFrameworkCore;

namespace DbptcSpms.Api.Services.Admin;

public sealed class SecurityPolicyService(
    AppDbContext dbContext,
    CurrentUserService currentUserService,
    AuditLogService auditLogService)
{
    public async Task<SecuritySettings> GetOrInitializeSettingsEntityAsync(CancellationToken ct = default)
    {
        var settings = await dbContext.SecuritySettings
            .Include(s => s.UpdatedBy)
            .OrderBy(s => s.Id)
            .FirstOrDefaultAsync(ct);

        if (settings is not null)
        {
            return settings;
        }

        settings = new SecuritySettings
        {
            PasswordExpiryDays = 90,
            MaxLoginAttempts = 5,
            MinRejectionWordCount = 50,
            TempPasswordValidityHours = 24
        };
        dbContext.SecuritySettings.Add(settings);
        await dbContext.SaveChangesAsync(ct);
        return settings;
    }

    public async Task<SecuritySettingsResponse> GetSettingsAsync(CancellationToken ct = default)
    {
        var settings = await GetOrInitializeSettingsEntityAsync(ct);
        return ToResponse(settings);
    }

    public async Task<SecuritySettingsResponse> UpdateSettingsAsync(
        UpdateSecuritySettingsRequest request,
        CancellationToken ct = default)
    {
        var actor = await currentUserService.GetCurrentUserAsync(ct);
        var settings = await GetOrInitializeSettingsEntityAsync(ct);

        settings.PasswordExpiryDays = request.PasswordExpiryDays;
        settings.MaxLoginAttempts = request.MaxLoginAttempts;
        settings.MinRejectionWordCount = request.MinRejectionWordCount;
        settings.TempPasswordValidityHours = request.TempPasswordValidityHours;
        settings.UpdatedById = actor.Id;
        settings.UpdatedBy = actor;

        await dbContext.SaveChangesAsync(ct);
        await auditLogService.RecordAsync(actor, "SECURITY_SETTINGS_UPDATED", "SecuritySettings", settings.Id,
            new
            {
                settings.PasswordExpiryDays,
                settings.MaxLoginAttempts,
                settings.MinRejectionWordCount,
                settings.TempPasswordValidityHours
            }, ct);

        return ToResponse(settings);
    }

    public async Task ValidateRejectionReasonAsync(string? reason, CancellationToken ct = default)
    {
        var settings = await GetOrInitializeSettingsEntityAsync(ct);
        int minWords = settings.MinRejectionWordCount;
        int wordCount = CountWords(reason);
        if (wordCount < minWords)
        {
            throw new BusinessRuleException(
                $"Rejection reason must contain at least {minWords} words (provided: {wordCount}).");
        }
    }

    public static int CountWords(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return 0;
        }
        return text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;
    }

    private static SecuritySettingsResponse ToResponse(SecuritySettings s) => new(
        s.Id,
        s.PasswordExpiryDays,
        s.MaxLoginAttempts,
        s.MinRejectionWordCount,
        s.TempPasswordValidityHours,
        s.UpdatedById,
        s.UpdatedBy?.Username,
        s.UpdatedAt);
}
