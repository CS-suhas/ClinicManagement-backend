using System.Globalization;
using ClinicManagement.Application.Common;
using ClinicManagement.Application.Common.Exceptions;
using ClinicManagement.Application.Common.Settings;
using ClinicManagement.Application.Interfaces;
using ClinicManagement.Application.Mapping;
using ClinicManagement.Application.Models;
using ClinicManagement.Application.Repositories;
using ClinicManagement.Domain.Exceptions;

namespace ClinicManagement.Application.Services;

public class ProviderAvailabilityService(
    IAppointmentQueries appointmentQueries,
    IAppointmentScheduleLookup scheduleLookup,
    IProviderRepository providerRepository,
    ClinicManagementSettings clinicSettings,
    TimeProvider timeProvider) : IProviderAvailabilityService
{
    private const int NextAvailableSearchDays = 14;

    public async Task<ProviderBusySlotsResponse> GetProviderBusySlotsAsync(Guid providerId, string? date)
    {
        RequestValidator.EnsureGuid(providerId, nameof(providerId), "Provider ID");
        var day = ParseBookingDate(date);

        var provider = await providerRepository.GetProviderByIdAsync(providerId);
        if (provider is null || !provider.IsAcceptingAppointments)
            throw new ResourceNotFoundException("Provider", providerId);

        var dayStart = new DateTimeOffset(day.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        var busyStartTimes = await scheduleLookup.GetActiveStartTimesInRangeAsync(
            providerId,
            dayStart,
            dayStart.AddDays(1));

        return new ProviderBusySlotsResponse(
            providerId,
            day,
            clinicSettings.DefaultAppointmentDurationMinutes,
            busyStartTimes);
    }

    public async Task<ProviderSummaryResponse> GetProviderSummaryAsync(Guid providerId)
    {
        RequestValidator.EnsureGuid(providerId, nameof(providerId), "Provider ID");

        var provider = await providerRepository.GetProviderByIdAsync(providerId);
        if (provider is null || !provider.IsAcceptingAppointments || provider.Clinic is null)
            throw new ResourceNotFoundException("Provider", providerId);

        var now = timeProvider.GetUtcNow();
        var todayStart = new DateTimeOffset(now.UtcDateTime.Date, TimeSpan.Zero);
        var duration = TimeSpan.FromMinutes(clinicSettings.DefaultAppointmentDurationMinutes);

        var busyStarts = await scheduleLookup.GetActiveStartTimesInRangeAsync(
            providerId,
            todayStart - duration,
            todayStart.AddDays(NextAvailableSearchDays) + duration);

        var nextAvailableStart = BookingSlotFinder.FindFirstAvailableStart(
            now,
            DateOnly.FromDateTime(todayStart.UtcDateTime),
            NextAvailableSearchDays,
            clinicSettings.DefaultClinicStartTime,
            clinicSettings.DefaultClinicEndTime,
            duration,
            busyStarts);

        var todayAppointments = await appointmentQueries.GetProviderAppointmentsInRangeAsync(
            providerId,
            todayStart,
            todayStart.AddDays(1),
            includeInactive: false);

        return new ProviderSummaryResponse(
            provider.ToResponse(),
            provider.Clinic.ToResponse(),
            nextAvailableStart,
            todayAppointments.Count);
    }

    private static DateOnly ParseBookingDate(string? date)
    {
        if (string.IsNullOrWhiteSpace(date))
            throw new DomainValidationException("Date is required in the format YYYY-MM-DD.", "date");
        if (!DateOnly.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day))
            throw new DomainValidationException("Date must be a valid calendar date in the format YYYY-MM-DD.", "date");
        return day;
    }
}
