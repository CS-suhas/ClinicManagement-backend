using ClinicManagement.Application.Common;
using ClinicManagement.Application.Interfaces;
using ClinicManagement.Application.Mapping;
using ClinicManagement.Application.Models;
using ClinicManagement.Application.Repositories;
using ClinicManagement.Domain.Enums;

namespace ClinicManagement.Application.Services;

public class ClinicSummaryService(
    IClinicRepository clinicRepository,
    IProviderRepository providerRepository,
    IStatusRepository statusRepository,
    ICurrentUser currentUser,
    TimeProvider timeProvider) : IClinicSummaryService
{
    private const int TopSpecialtyCount = 3;
    private const int ProviderPreviewCount = 5;

    public async Task<ClinicSummaryResponse> GetClinicSummaryAsync(Guid clinicId)
    {
        RequestValidator.EnsureGuid(clinicId, nameof(clinicId), "Clinic ID");
        currentUser.RequireAuthenticated();

        var clinic = await clinicRepository.GetRequiredClinicAsync(clinicId);

        var verifiedProviders = (await providerRepository.GetProvidersByClinicIdAsync(clinicId))
            .Where(provider => provider.VerificationStatus == ProviderVerificationStatus.VERIFIED)
            .OrderBy(provider => provider.LastName, StringComparer.Ordinal)
            .ThenBy(provider => provider.FirstName, StringComparer.Ordinal)
            .ToList();

        var todayStart = new DateTimeOffset(timeProvider.GetUtcNow().UtcDateTime.Date, TimeSpan.Zero);
        var todayCounts = await statusRepository.GetClinicCountsAsync(
            [clinicId],
            todayStart,
            todayStart.AddDays(1));

        var topSpecialties = verifiedProviders
            .GroupBy(provider => provider.Specialty, StringComparer.Ordinal)
            .OrderByDescending(group => group.Count())
            .ThenBy(group => group.Key, StringComparer.Ordinal)
            .Take(TopSpecialtyCount)
            .Select(group => group.Key)
            .ToList();

        return new ClinicSummaryResponse(
            clinic.ToResponse(),
            verifiedProviders.Count,
            todayCounts.TodayAppointmentCount,
            topSpecialties,
            verifiedProviders.Take(ProviderPreviewCount).Select(provider => provider.ToResponse()).ToList());
    }
}
