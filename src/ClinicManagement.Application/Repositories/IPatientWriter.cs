using ClinicManagement.Domain.Entities;

namespace ClinicManagement.Application.Repositories;

/// <summary>Creates, updates and deletes patient records.</summary>
public interface IPatientWriter
{
    Task<Guid> AddPatientAsync(Patient patient);
    Task<Guid> UpdatePatientAsync(Patient patient);
    Task<Guid> DeletePatientAsync(Guid patientId);
    Task<bool> HasDependentRecordsAsync(Guid patientId);
}
