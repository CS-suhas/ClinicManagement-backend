using ClinicManagement.Application.Models;

namespace ClinicManagement.Application.Interfaces;

/// <summary>Builds the at-a-glance summary of a patient and their visits.</summary>
public interface IPatientSummaryService
{
    Task<PatientSummaryResponse> GetPatientSummaryAsync(Guid patientId);
}
