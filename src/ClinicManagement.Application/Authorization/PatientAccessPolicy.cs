using ClinicManagement.Application.Common;
using ClinicManagement.Application.Common.Exceptions;
using ClinicManagement.Application.Interfaces;
using ClinicManagement.Application.Repositories;
using ClinicManagement.Domain.Entities;
using ClinicManagement.Domain.Enums;

namespace ClinicManagement.Application.Authorization;

public sealed class PatientAccessPolicy(ICurrentUser currentUser) : IPatientAccessPolicy
{
    public async Task EnsureCanReadAsync(Guid patientId)
    {
        currentUser.RequireAuthenticated();
        if (currentUser.IsAdministrator())
            return;

        await EnsureCanEditAsync(patientId);
    }

    public async Task EnsureCanEditAsync(Guid patientId)
    {
        var patient = await currentUser.RequirePatientAsync();
        if (patient.Id != patientId)
            throw new ForbiddenException($"Patient '{patientId}' is not the signed-in patient.");
    }

    public async Task<PatientSummaryScope> ResolveSummaryScopeAsync(
        Guid patientId,
        IReadOnlyCollection<Appointment> appointments)
    {
        currentUser.RequireAuthenticated();
        if (currentUser.IsAdministrator())
            return PatientSummaryScope.All;

        if (await currentUser.GetPatientAsync() is { } self && self.Id == patientId)
            return PatientSummaryScope.All;

        var administeredClinicIds = (await currentUser.GetAdministeredClinicIdsAsync()).ToHashSet();
        if (administeredClinicIds.Count > 0
            && appointments.Any(appointment => administeredClinicIds.Contains(appointment.Provider.ClinicId)))
        {
            return PatientSummaryScope.ForClinics(administeredClinicIds);
        }

        if (await currentUser.GetProviderAsync() is { VerificationStatus: ProviderVerificationStatus.VERIFIED } doctor
            && appointments.Any(appointment => appointment.ProviderId == doctor.Id))
        {
            return PatientSummaryScope.ForProvider(doctor.Id);
        }

        throw new ForbiddenException($"Patient '{patientId}' summary is not visible to the signed-in user.");
    }

    public async Task<PatientSearchScope> ResolveSearchScopeAsync()
    {
        if (currentUser.IsAdministrator())
            return PatientSearchScope.All;

        var provider = await currentUser.GetProviderAsync();
        Guid? providerId = provider is { VerificationStatus: ProviderVerificationStatus.VERIFIED } ? provider.Id : null;
        var clinicIds = (await currentUser.GetAdministeredClinicIdsAsync()).Distinct().ToList();

        return new PatientSearchScope(false, providerId, clinicIds);
    }
}
