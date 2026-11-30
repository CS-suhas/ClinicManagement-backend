using ClinicManagement.Application.Common.Exceptions;
using ClinicManagement.Application.Services;
using ClinicManagement.Domain.Entities;
using ClinicManagement.Domain.Exceptions;
using static ClinicManagement.Application.Tests.ClinicTestDoubles;

namespace ClinicManagement.Application.Tests;

public class ClinicAdminServiceTests
{
    [Fact]
    public async Task AddClinicAdminAsync_StoresAdminForExistingClinic()
    {
        var clinic = Clinic.Create(Guid.NewGuid(), "Downtown Clinic", "10 Main St", "555-0100");
        var adminRepository = new FakeClinicAdminRepository();
        var userRepository = new FakeUserRepository();
        var service = CreateService(
            new FakeClinicRepository { ExistingClinic = clinic },
            adminRepository,
            userRepository);

        var id = await service.AddClinicAdminAsync(clinic.Id, " subject-123 ");

        Assert.NotNull(adminRepository.Added);
        Assert.Equal(id, adminRepository.Added.Id);
        Assert.Equal(clinic.Id, adminRepository.Added.ClinicId);
        var user = Assert.Single(userRepository.Users);
        Assert.Equal("subject-123", user.IdentitySubject);
        Assert.Equal(user.Id, adminRepository.Added.UserId);
    }

    [Fact]
    public async Task AddClinicAdminAsync_ThrowsNotFoundForUnknownClinic()
    {
        var adminRepository = new FakeClinicAdminRepository();
        var service = CreateService(new FakeClinicRepository(), adminRepository);

        await Assert.ThrowsAsync<ResourceNotFoundException>(
            () => service.AddClinicAdminAsync(Guid.NewGuid(), "subject-123"));

        Assert.Null(adminRepository.Added);
    }

    [Fact]
    public async Task AddClinicAdminAsync_ThrowsConflictWhenIdentityAlreadyAdministersClinic()
    {
        var clinic = Clinic.Create(Guid.NewGuid(), "Downtown Clinic", "10 Main St", "555-0100");
        var adminRepository = new FakeClinicAdminRepository { AlreadyAdmin = true };
        var service = CreateService(
            new FakeClinicRepository { ExistingClinic = clinic },
            adminRepository);

        await Assert.ThrowsAsync<ClinicAdminAlreadyAssignedException>(
            () => service.AddClinicAdminAsync(clinic.Id, "subject-123"));

        Assert.Null(adminRepository.Added);
    }

    private static ClinicAdminService CreateService(
        FakeClinicRepository clinicRepository,
        FakeClinicAdminRepository clinicAdminRepository,
        FakeUserRepository? userRepository = null) =>
        new(clinicRepository, userRepository ?? new FakeUserRepository(), clinicAdminRepository);
}
