using ClinicManagement.Application.Models;

namespace ClinicManagement.Application.Interfaces;

/// <summary>Builds the at-a-glance summary of a clinic.</summary>
public interface IClinicSummaryService
{
    Task<ClinicSummaryResponse> GetClinicSummaryAsync(Guid clinicId);
}
