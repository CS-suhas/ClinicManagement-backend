using System.Globalization;
using ClinicManagement.Application.Authorization;
using ClinicManagement.Application.Interfaces;
using ClinicManagement.Application.Repositories;
using ClinicManagement.Application.Common;
using ClinicManagement.Application.Common.Exceptions;
using ClinicManagement.Application.Common.Settings;
using ClinicManagement.Domain.Entities;
using ClinicManagement.Domain.Exceptions;
using ClinicManagement.Application.Models;
using ClinicManagement.Application.Mapping;

namespace ClinicManagement.Application.Services;

public class AppointmentService(
    IAppointmentRepository appointmentRepository,
    IPatientRepository patientRepository,
    IClinicRepository clinicRepository,
    IProviderRepository providerRepository,
    IAppointmentAccessPolicy accessPolicy,
    ClinicManagementSettings clinicSettings,
    TimeProvider timeProvider) : IAppointmentService
{
    public async Task<Guid> AddAppointmentAsync(AppointmentRequest request)
    {
        var patient = await accessPolicy.RequireBookingPatientAsync();
        request = request with { PatientId = patient.Id };
        var currentTime = timeProvider.GetUtcNow();
        ValidateRequest(request, currentTime);
        EnsureAppointmentWithinClinicHours(request.AppointmentDateTime);

        var patientExists = await patientRepository.PatientExistsAsync(request.PatientId);

        if (!patientExists)
        {
            throw new ResourceNotFoundException("Patient", request.PatientId);
        }

        var provider = await providerRepository.GetProviderByIdAsync(request.ProviderId)
            ?? throw new ResourceNotFoundException("Provider", request.ProviderId);
        if (!provider.IsAcceptingAppointments)
        {
            throw new ProviderNotAcceptingAppointmentsException(request.ProviderId);
        }

        await EnsureNoProviderAppointmentOverlapAsync(
            request.ProviderId,
            request.AppointmentDateTime,
            null);

        var newAppointment = request.ToEntity(currentTime);
        await appointmentRepository.AddAppointmentAsync(newAppointment, request.PatientId, request.ProviderId);
        return request.Id;
    }

    public async Task<Guid> DeleteAppointmentAsync(Guid appointmentId)
    {
        RequestValidator.EnsureGuid(appointmentId, nameof(appointmentId), "Appointment ID");

        if (await appointmentRepository.GetAppointmentByIdAsync(appointmentId) is null)
            throw new ResourceNotFoundException("Appointment", appointmentId);

        return await appointmentRepository.DeleteAppointmentAsync(appointmentId);
    }

    public async Task<List<AppointmentResponse>> GetAllAppointmentsAsync()
    {
        return (await appointmentRepository.GetAllAppointmentsAsync())
            .Select(appointment => appointment.ToResponse())
            .ToList();
    }

    public async Task<PagedResponse<AppointmentListResponse>> SearchAppointmentsAsync(
        AppointmentSearchQuery query)
    {
        var scoped = await accessPolicy.ScopeSearchAsync(query);
        var offset = scoped.GetOffset();
        var (items, totalCount) = await appointmentRepository.SearchAppointmentsAsync(scoped, offset);
        return new PagedResponse<AppointmentListResponse>(items, totalCount, scoped.Page, scoped.PageSize);
    }

    public async Task<AppointmentResponse> GetAppointmentByIdAsync(Guid appointmentId)
    {
        var appointment = await GetViewableAppointmentAsync(appointmentId);
        return appointment.ToResponse();
    }

    public async Task<ProviderBusySlotsResponse> GetProviderBusySlotsAsync(Guid providerId, string? date)
    {
        RequestValidator.EnsureGuid(providerId, nameof(providerId), "Provider ID");
        var day = ParseBookingDate(date);

        var provider = await providerRepository.GetProviderByIdAsync(providerId);
        if (provider is null || !provider.IsAcceptingAppointments)
            throw new ResourceNotFoundException("Provider", providerId);

        var dayStart = new DateTimeOffset(day.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        var busyStartTimes = await appointmentRepository.GetActiveStartTimesInRangeAsync(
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

        var busyStarts = await appointmentRepository.GetActiveStartTimesInRangeAsync(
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

        var todayAppointments = await appointmentRepository.GetProviderAppointmentsInRangeAsync(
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

    private const int NextAvailableSearchDays = 14;

    private static DateOnly ParseBookingDate(string? date)
    {
        if (string.IsNullOrWhiteSpace(date))
            throw new DomainValidationException("Date is required in the format YYYY-MM-DD.", "date");
        if (!DateOnly.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day))
            throw new DomainValidationException("Date must be a valid calendar date in the format YYYY-MM-DD.", "date");
        return day;
    }

    public async Task<PatientResponse> GetPatientByAppointmentIdAsync(Guid appointmentId) =>
        (await GetViewableAppointmentAsync(appointmentId)).Patient.ToResponse();

    public async Task<ProviderResponse> GetProviderByAppointmentIdAsync(Guid appointmentId)
    {
        var appointment = await GetViewableAppointmentAsync(appointmentId);
        var provider = await providerRepository.GetProviderByIdAsync(appointment.ProviderId)
            ?? throw new ResourceNotFoundException("Provider", appointment.ProviderId);
        return provider.ToResponse();
    }

    public async Task<ClinicResponse> GetClinicByAppointmentIdAsync(Guid appointmentId)
    {
        var appointment = await GetViewableAppointmentAsync(appointmentId);
        var clinicId = appointment.Provider.ClinicId;
        var clinic = await clinicRepository.GetClinicByIdAsync(clinicId)
            ?? throw new ResourceNotFoundException("Clinic", clinicId);
        return clinic.ToResponse();
    }

    public async Task<Guid> UpdateAppointmentAsync(AppointmentRequest request)
    {
        var currentTime = timeProvider.GetUtcNow();
        ValidateRequest(request, currentTime);
        EnsureAppointmentWithinClinicHours(request.AppointmentDateTime);

        var existingAppointment = await appointmentRepository.GetAppointmentByIdAsync(request.Id)
            ?? throw new ResourceNotFoundException("Appointment", request.Id);

        if (existingAppointment.AppointmentDateTime != request.AppointmentDateTime
            || existingAppointment.ProviderId != request.ProviderId)
        {
            await EnsureNoProviderAppointmentOverlapAsync(
                request.ProviderId,
                request.AppointmentDateTime,
                request.Id);
        }
        return await appointmentRepository.UpdateAppointmentAsync(
            request.ToEntity(currentTime),
            request.PatientId,
            request.ProviderId);
    }

    public Task ConfirmAppointmentAsync(Guid appointmentId) =>
        ChangeProviderStatusAsync(appointmentId, (appointment, now) => appointment.Confirm(now));

    public Task DeclineAppointmentAsync(Guid appointmentId) =>
        ChangeProviderStatusAsync(appointmentId, (appointment, now) => appointment.Decline(now));

    public async Task CancelAppointmentAsync(Guid appointmentId)
    {
        var appointment = await GetRequiredAppointmentAsync(appointmentId);
        await accessPolicy.EnsureCanCancelAsync(appointment);
        await ApplyStatusChangeAsync(appointment, (item, now) => item.Cancel(now));
    }

    public Task CompleteAppointmentAsync(Guid appointmentId) =>
        ChangeProviderStatusAsync(appointmentId, (appointment, now) => appointment.Complete(now));

    private async Task ChangeProviderStatusAsync(Guid appointmentId, Action<Appointment, DateTimeOffset> transition)
    {
        var appointment = await GetRequiredAppointmentAsync(appointmentId);
        await accessPolicy.EnsureCanRespondAsync(appointment);
        await ApplyStatusChangeAsync(appointment, transition);
    }

    private async Task ApplyStatusChangeAsync(Appointment appointment, Action<Appointment, DateTimeOffset> transition)
    {
        var expected = appointment.Status;
        transition(appointment, timeProvider.GetUtcNow());

        if (!await appointmentRepository.TryUpdateStatusAsync(appointment.Id, expected, appointment.Status))
            throw new ConcurrentModificationException("Appointment", appointment.Id);
    }

    private static void ValidateRequest(AppointmentRequest request, DateTimeOffset currentTime)
    {
        RequestValidator.EnsureGuid(request.Id, "id", "Appointment ID");
        RequestValidator.EnsureGuid(request.PatientId, "patientId", "Patient ID");
        RequestValidator.EnsureGuid(request.ProviderId, "providerId", "Provider ID");
        RequestValidator.EnsureFutureDateTime(
            request.AppointmentDateTime,
            currentTime,
            "appointmentDateTime");
    }

    private async Task<Appointment> GetRequiredAppointmentAsync(Guid appointmentId)
    {
        RequestValidator.EnsureGuid(appointmentId, nameof(appointmentId), "Appointment ID");

        return await appointmentRepository.GetAppointmentByIdAsync(appointmentId)
            ?? throw new ResourceNotFoundException("Appointment", appointmentId);
    }

    private async Task<Appointment> GetViewableAppointmentAsync(Guid appointmentId)
    {
        var appointment = await GetRequiredAppointmentAsync(appointmentId);
        await accessPolicy.EnsureCanViewAsync(appointment);
        return appointment;
    }

    private void EnsureAppointmentWithinClinicHours(DateTimeOffset appointmentDateTime)
    {
        var appointmentEnd = appointmentDateTime.AddMinutes(clinicSettings.DefaultAppointmentDurationMinutes);
        var appointmentStartTime = TimeOnly.FromDateTime(appointmentDateTime.DateTime);
        var appointmentEndTime = TimeOnly.FromDateTime(appointmentEnd.DateTime);

        if (appointmentStartTime < clinicSettings.DefaultClinicStartTime
            || appointmentEnd.Date != appointmentDateTime.Date
            || appointmentEndTime > clinicSettings.DefaultClinicEndTime)
        {
            throw new AppointmentOutsideClinicHoursException(
                clinicSettings.DefaultClinicStartTime,
                clinicSettings.DefaultClinicEndTime);
        }
    }

    private async Task EnsureNoProviderAppointmentOverlapAsync(
        Guid providerId,
        DateTimeOffset requestedAppointmentDateTime,
        Guid? excludedAppointmentId)
    {
        var duration = TimeSpan.FromMinutes(clinicSettings.DefaultAppointmentDurationMinutes);
        var hasOverlap = await appointmentRepository.HasProviderAppointmentOverlapAsync(
            providerId,
            requestedAppointmentDateTime - duration,
            requestedAppointmentDateTime + duration,
            excludedAppointmentId);
        if (hasOverlap)
        {
            throw new ProviderAppointmentOverlapException(providerId);
        }
    }
}