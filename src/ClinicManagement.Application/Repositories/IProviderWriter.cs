using ClinicManagement.Domain.Entities;
using ClinicManagement.Domain.Enums;

namespace ClinicManagement.Application.Repositories;

/// <summary>Creates, updates and deletes providers, including verification status transitions.</summary>
public interface IProviderWriter
{
    Task<Guid> AddProviderAsync(Provider request, Guid clinicId);
    Task<Guid> UpdateProviderAsync(Provider request, Guid clinicId);
    Task<Guid> DeleteProviderAsync(Guid providerId);
    Task<bool> HasAppointmentsAsync(Guid providerId);
    Task<bool> TryUpdateVerificationStatusAsync(
        Guid providerId,
        ProviderVerificationStatus expected,
        ProviderVerificationStatus next);
}
