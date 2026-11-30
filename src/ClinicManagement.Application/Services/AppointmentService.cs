using ClinicManagement.Application.Authorization;
using ClinicManagement.Application.Interfaces;
using ClinicManagement.Application.Repositories;
using ClinicManagement.Application.Common;
using ClinicManagement.Application.Common.Exceptions;
using ClinicManagement.Application.Scheduling;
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
    IAppointmentSchedulingPolicy schedulingPolicy,
    TimeProvider timeProvider) : IAppointmentService
{
    public async Task<Guid> AddAppointmentAsync(AppointmentRequest request)
    {
        var patient = await accessPolicy.RequireBookingPatientAsync();
        request = request with { PatientId = patient.Id };
        var currentTime = timeProvider.GetUtcNow();
        ValidateRequest(request, currentTime);
        schedulingPolicy.EnsureWithinClinicHours(request.AppointmentDateTime);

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

        await schedulingPolicy.EnsureNoProviderOverlapAsync(
            request.ProviderId,
            request.AppointmentDateTime,
            null);

        var newAppointment = request.ToEntity(currentTime);
        await appointmentRepository.AddAppointmentAsync(newAppointment, request.PatientId, request.ProviderId);
        return request.Id;
    }

    public async Task<Guid> DeleteAppointmentAsync(Guid appointmentId)
    {
        await appointmentRepository.GetRequiredAppointmentAsync(appointmentId);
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
        schedulingPolicy.EnsureWithinClinicHours(request.AppointmentDateTime);

        var existingAppointment = await appointmentRepository.GetAppointmentByIdAsync(request.Id)
            ?? throw new ResourceNotFoundException("Appointment", request.Id);

        if (existingAppointment.AppointmentDateTime != request.AppointmentDateTime
            || existingAppointment.ProviderId != request.ProviderId)
        {
            await schedulingPolicy.EnsureNoProviderOverlapAsync(
                request.ProviderId,
                request.AppointmentDateTime,
                request.Id);
        }
        return await appointmentRepository.UpdateAppointmentAsync(
            request.ToEntity(currentTime),
            request.PatientId,
            request.ProviderId);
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

    private async Task<Appointment> GetViewableAppointmentAsync(Guid appointmentId)
    {
        var appointment = await appointmentRepository.GetRequiredAppointmentAsync(appointmentId);
        await accessPolicy.EnsureCanViewAsync(appointment);
        return appointment;
    }
}
