using ClinicManagement.Application.Models;
using ClinicManagement.Domain.Entities;
using ClinicManagement.Domain.Enums;

namespace ClinicManagement.Application.Repositories;

/// <summary>Reads and maintains the allergies recorded against a patient.</summary>
public interface IPatientAllergyRepository
{
    Task<IEnumerable<PatientAllergy>> GetAllergiesByPatientIdAsync(Guid patientId);
    Task<(IReadOnlyList<PatientAllergy> Items, int TotalCount)> SearchPatientAllergiesAsync(
        Guid patientId,
        PageQuery query,
        int offset);
    Task<(IReadOnlyList<AllergyType> Items, int TotalCount)> GetSelectableAllergyTypesAsync(
        Guid patientId,
        Guid? selectedAllergyId,
        PageQuery query,
        int offset);
    Task<Guid> UpsertPatientAllergyAsync(
        Guid patientId,
        Guid allergyId,
        AllergySeverity severity,
        string? notes);
    Task<Guid> DeletePatientAllergyAsync(Guid patientId, Guid allergyId);
}
