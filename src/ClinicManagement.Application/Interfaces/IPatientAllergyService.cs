using ClinicManagement.Application.Models;

namespace ClinicManagement.Application.Interfaces;

/// <summary>Reads and records a patient's allergies.</summary>
public interface IPatientAllergyService
{
    Task<IEnumerable<PatientAllergyResponse>> GetPatientAllergiesAsync(Guid patientId);
    Task<PagedResponse<PatientAllergyResponse>> SearchPatientAllergiesAsync(Guid patientId, PageQuery query);
    Task<PagedResponse<AllergyTypeResponse>> GetSelectableAllergyTypesAsync(
        Guid patientId,
        Guid? selectedAllergyId,
        PageQuery query);
    Task<Guid> UpsertPatientAllergyAsync(Guid patientId, PatientAllergyRequest request);
    Task<Guid> DeletePatientAllergyAsync(Guid patientId, Guid allergyId);
}
