using ClinicManagement.Application.Repositories;
using ClinicManagement.Domain.Entities;

namespace ClinicManagement.Application.Authorization;

/// <summary>Decides who may read, edit and summarise a patient's records.</summary>
public interface IPatientAccessPolicy
{
    /// <summary>The patient themself or an administrator may read the patient's records.</summary>
    Task EnsureCanReadAsync(Guid patientId);

    /// <summary>Only the patient themself may edit the patient's profile and allergies.</summary>
    Task EnsureCanEditAsync(Guid patientId);

    /// <summary>
    /// Resolves which of the patient's appointments the signed-in user may see in the patient summary:
    /// all of them for administrators and the patient, those of administered clinics for clinic administrators,
    /// and their own for a verified provider who treats the patient.
    /// </summary>
    Task<PatientSummaryScope> ResolveSummaryScopeAsync(Guid patientId, IReadOnlyCollection<Appointment> appointments);

    /// <summary>
    /// Resolves which patients the signed-in user may find through global search: every patient for administrators,
    /// otherwise the patients of the caller's verified provider profile and of the clinics they administer.
    /// </summary>
    Task<PatientSearchScope> ResolveSearchScopeAsync();
}
