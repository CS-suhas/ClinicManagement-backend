using ClinicManagement.Application.Common;
using ClinicManagement.Application.Common.Exceptions;
using ClinicManagement.Application.Interfaces;
using ClinicManagement.Application.Models;
using ClinicManagement.Domain.Entities;

namespace ClinicManagement.Application.Authorization;

public sealed class AppointmentAccessPolicy(ICurrentUser currentUser) : IAppointmentAccessPolicy
{
    public Task<Patient> RequireBookingPatientAsync() => currentUser.RequirePatientAsync();

    public async Task<AppointmentSearchQuery> ScopeSearchAsync(AppointmentSearchQuery query)
    {
        currentUser.RequireAuthenticated();
        if (currentUser.IsAdministrator())
            return query;
        if (query.ClinicId is { } clinicId && await currentUser.IsClinicAdminOfAsync(clinicId))
            return query;
        if (await currentUser.GetPatientAsync() is { } patient)
            return query with { PatientId = ScopeTo(query.PatientId, patient.Id) };
        if (await currentUser.GetProviderAsync() is { } provider)
            return query with
            {
                ProviderId = ScopeTo(query.ProviderId, provider.Id),
                ProviderIds = ScopeToAll(query.ProviderIds, provider.Id)
            };

        throw new ForbiddenException("Appointment search requires a patient, a provider, or a clinic administrator.");
    }

    public async Task EnsureCanViewAsync(Appointment appointment)
    {
        currentUser.RequireAuthenticated();
        if (currentUser.IsAdministrator() || await IsParticipantAsync(appointment))
            return;
        if (await currentUser.IsClinicAdminOfAsync(appointment.Provider.ClinicId))
            return;

        throw new ForbiddenException($"Appointment '{appointment.Id}' is not visible to the signed-in user.");
    }

    public async Task EnsureCanCancelAsync(Appointment appointment)
    {
        currentUser.RequireAuthenticated();
        if (!await IsParticipantAsync(appointment))
            throw new ForbiddenException("Only the appointment's patient or provider can cancel it.");
    }

    public Task EnsureCanRespondAsync(Appointment appointment) =>
        currentUser.RequireVerifiedProviderAsync(appointment.ProviderId);

    private static Guid ScopeTo(Guid? requested, Guid owned)
    {
        if (requested is { } value && value != owned)
            throw new ForbiddenException("Appointments of other patients or providers cannot be searched.");
        return owned;
    }

    private static Guid[]? ScopeToAll(Guid[]? requested, Guid owned)
    {
        if (requested is not null && requested.Any(value => value != owned))
            throw new ForbiddenException("Appointments of other patients or providers cannot be searched.");
        return requested;
    }

    private async Task<bool> IsParticipantAsync(Appointment appointment)
    {
        if (await currentUser.GetPatientAsync() is { } patient && patient.Id == appointment.PatientId)
            return true;

        return await currentUser.GetProviderAsync() is { } provider && provider.Id == appointment.ProviderId;
    }
}
