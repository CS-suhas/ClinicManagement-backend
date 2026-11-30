using ClinicManagement.Application.Common.Exceptions;
using ClinicManagement.Application.Repositories;
using ClinicManagement.Domain.Entities;

namespace ClinicManagement.Application.Services;

internal static class PatientReaderExtensions
{
    /// <summary>Loads the patient, or throws 404 when it does not exist.</summary>
    public static async Task<Patient> GetRequiredPatientAsync(
        this IPatientReader patientReader,
        Guid patientId) =>
        await patientReader.GetPatientByIdAsync(patientId)
            ?? throw new ResourceNotFoundException("Patient", patientId);
}
