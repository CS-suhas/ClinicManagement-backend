using ClinicManagement.Application.Common.Exceptions;
using ClinicManagement.Application.Repositories;
using ClinicManagement.Domain.Entities;

namespace ClinicManagement.Application.Services;

internal static class ClinicRepositoryExtensions
{
    /// <summary>Loads the clinic, or throws 404 when it does not exist.</summary>
    public static async Task<Clinic> GetRequiredClinicAsync(
        this IClinicRepository clinicRepository,
        Guid clinicId) =>
        await clinicRepository.GetClinicByIdAsync(clinicId)
            ?? throw new ResourceNotFoundException("Clinic", clinicId);
}
