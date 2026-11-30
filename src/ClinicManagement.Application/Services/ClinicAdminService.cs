using ClinicManagement.Application.Common;
using ClinicManagement.Application.Interfaces;
using ClinicManagement.Application.Repositories;
using ClinicManagement.Domain.Entities;
using ClinicManagement.Domain.Exceptions;

namespace ClinicManagement.Application.Services;

public class ClinicAdminService(
    IClinicRepository clinicRepository,
    IUserRepository userRepository,
    IClinicAdminRepository clinicAdminRepository) : IClinicAdminService
{
    public async Task<Guid> AddClinicAdminAsync(Guid clinicId, string identitySubject)
    {
        RequestValidator.EnsureGuid(clinicId, nameof(clinicId), "Clinic ID");

        await clinicRepository.GetRequiredClinicAsync(clinicId);

        RequestValidator.EnsureText(identitySubject, nameof(identitySubject), "Identity subject");

        var user = await userRepository.GetOrCreateAsync(identitySubject.Trim());
        if (await clinicAdminRepository.IsAdminOfClinicAsync(user.Id, clinicId))
            throw new ClinicAdminAlreadyAssignedException(user.IdentitySubject, clinicId);

        var clinicAdmin = ClinicAdmin.Create(Guid.NewGuid(), clinicId, user.Id);

        await clinicAdminRepository.AddAsync(clinicAdmin);
        return clinicAdmin.Id;
    }
}
