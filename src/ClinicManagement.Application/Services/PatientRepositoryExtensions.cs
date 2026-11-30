using ClinicManagement.Application.Common.Exceptions;
using ClinicManagement.Application.Repositories;
using ClinicManagement.Domain.Entities;

namespace ClinicManagement.Application.Services;

internal static class PatientRepositoryExtensions
{
    /// <summary>Loads the patient, or throws 404 when it does not exist.</summary>
    public static async Task<Patient> GetRequiredPatientAsync(
        this IPatientRepository patientRepository,
        Guid patientId) =>
        await patientRepository.GetPatientByIdAsync(patientId)
            ?? throw new ResourceNotFoundException("Patient", patientId);
}
