using ClinicManagement.Application.Models;

namespace ClinicManagement.Application.Interfaces;

/// <summary>Answers when a provider is free to be booked.</summary>
public interface IProviderAvailabilityService
{
    Task<ProviderBusySlotsResponse> GetProviderBusySlotsAsync(Guid providerId, string? date);
    Task<ProviderSummaryResponse> GetProviderSummaryAsync(Guid providerId);
}
