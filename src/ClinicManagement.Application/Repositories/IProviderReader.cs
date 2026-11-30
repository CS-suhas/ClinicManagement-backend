using ClinicManagement.Domain.Entities;

namespace ClinicManagement.Application.Repositories;

/// <summary>Reads provider entities.</summary>
public interface IProviderReader
{
    Task<Provider?> GetProviderByIdAsync(Guid providerId);
    Task<Provider?> GetByUserIdAsync(Guid userId);
    Task<IEnumerable<Provider>> GetAllProvidersAsync();
    Task<IEnumerable<Provider>> GetProvidersByClinicIdAsync(Guid clinicId);
}
