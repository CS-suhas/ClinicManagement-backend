using ClinicManagement.Application.Models;

namespace ClinicManagement.Application.Interfaces;

public interface IPatientService
{
    Task<PatientResponse> GetPatientByIdAsync(Guid patientId);
    Task<List<PatientListItemResponse>> GetAllPatientsAsync();
    Task<List<AppointmentResponse>> GetAppointmentsByPatientIdAsync(Guid patientId);
    Task<Guid> AddPatientAsync(PatientRequest patient);
    Task<Guid> UpdatePatientAsync(PatientRequest patient);
    Task<Guid> DeletePatientAsync(Guid patientId);
    Task<PagedResponse<PatientListItemResponse>> SearchPatientsAsync(PageQuery query);
}
