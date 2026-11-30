using ClinicManagement.Application.Models;
using ClinicManagement.Domain.Entities;

namespace ClinicManagement.Application.Repositories;

/// <summary>Reads patient records and list read models.</summary>
public interface IPatientReader
{
    Task<Patient?> GetPatientByIdAsync(Guid patientId);
    Task<bool> PatientExistsAsync(Guid patientId);
    Task<Patient?> GetByUserIdAsync(Guid userId);
    Task<IEnumerable<Patient>> GetAllPatientsAsync();
    Task<(IReadOnlyList<Patient> Items, int TotalCount)> SearchPatientsAsync(PageQuery query, int offset);
    Task<IReadOnlyDictionary<Guid, PatientAllergySummary>> GetAllergySummariesAsync(IReadOnlyCollection<Guid>? patientIds);
}
