using ClinicManagement.Application.Authorization;
using ClinicManagement.Application.Models;
using ClinicManagement.Application.Services;
using ClinicManagement.Application.Common.Exceptions;
using ClinicManagement.Domain.Entities;
using static ClinicManagement.Application.Tests.ClinicTestDoubles;

namespace ClinicManagement.Application.Tests;

public class ClinicServiceTests
{
    [Fact]
    public async Task AddClinicAsync_PersistsClinicAndReturnsItsId()
    {
        var repository = new FakeClinicRepository();
        var service = CreateService(repository);
        var request = new ClinicRequest(Guid.NewGuid(), "  Downtown Clinic ", "  10 Main St  ", " 555-0100 ");

        var result = await service.AddClinicAsync(request);

        Assert.Equal(request.Id, result);
        Assert.NotNull(repository.AddedClinic);
        Assert.Equal("Downtown Clinic", repository.AddedClinic.Name);
        Assert.Equal("10 Main St", repository.AddedClinic.Address);
        Assert.Equal("555-0100", repository.AddedClinic.PhoneNumber);
    }

    [Fact]
    public async Task AddClinicAsync_AllowsMissingPhoneNumber()
    {
        var repository = new FakeClinicRepository();
        var service = CreateService(repository);
        var request = new ClinicRequest(Guid.NewGuid(), "Downtown Clinic", null);

        await service.AddClinicAsync(request);

        Assert.NotNull(repository.AddedClinic);
        Assert.Null(repository.AddedClinic.PhoneNumber);
    }

    [Fact]
    public async Task UpdateClinicAsync_AllowsMissingPhoneNumber()
    {
        var clinicId = Guid.NewGuid();
        var repository = new FakeClinicRepository
        {
            ExistingClinic = Clinic.Create(clinicId, "Downtown Clinic", null, "555-0100")
        };
        var service = CreateService(repository);

        await service.UpdateClinicAsync(new ClinicRequest(clinicId, "Downtown Clinic", null));

        Assert.NotNull(repository.UpdatedClinic);
        Assert.Null(repository.UpdatedClinic.PhoneNumber);
    }

    [Fact]
    public async Task DeleteClinicAsync_ThrowsWhenClinicDoesNotExist()
    {
        var repository = new FakeClinicRepository();
        var service = CreateService(repository);

        await Assert.ThrowsAsync<ResourceNotFoundException>(() => service.DeleteClinicAsync(Guid.NewGuid()));

        Assert.Null(repository.DeletedClinicId);
    }

    [Fact]
    public async Task GetProvidersByClinicIdAsync_ReturnsClinicProviders()
    {
        var clinic = Clinic.Create(Guid.NewGuid(), "Clinic", null, null);
        var provider = Provider.Create(Guid.NewGuid(), "Grace", "Hopper", "Computing", clinic);
        var providers = new FakeProviderRepository();
        providers.Providers.Add(provider);
        var service = CreateService(
            new FakeClinicRepository { ExistingClinic = clinic },
            providers);

        var result = await service.GetProvidersByClinicIdAsync(clinic.Id);

        var response = Assert.Single(result);
        Assert.Equal(provider.Id, response.Id);
        Assert.Equal(clinic.Id, response.ClinicId);
    }

    [Fact]
    public async Task GetAppointmentsByClinicIdAsync_ReturnsAppointmentsForClinicProviders()
    {
        var clinic = Clinic.Create(Guid.NewGuid(), "Clinic", null, null);
        var provider = Provider.Create(Guid.NewGuid(), "Grace", "Hopper", "Computing", clinic);
        var patient = Patient.Create(
            Guid.NewGuid(),
            "Ada",
            "Lovelace",
            new DateOnly(1985, 12, 10),
            "ada@example.com",
            "555-0100");
        var appointment = Appointment.Create(
            Guid.NewGuid(),
            DateTimeOffset.UtcNow.AddDays(1),
            "Checkup",
            patient,
            provider,
            DateTimeOffset.UtcNow);
        var appointments = new FakeAppointmentRepository();
        appointments.Appointments.Add(appointment);
        var service = CreateService(
            new FakeClinicRepository { ExistingClinic = clinic },
            new FakeProviderRepository(),
            appointments);

        var result = await service.GetAppointmentsByClinicIdAsync(clinic.Id);

        var response = Assert.Single(result);
        Assert.Equal(appointment.Id, response.Id);
        Assert.Equal(provider.Id, response.ProviderId);
    }

    [Fact]
    public async Task GetProvidersByClinicIdAsync_ThrowsWhenClinicDoesNotExist()
    {
        var service = CreateService(new FakeClinicRepository());

        await Assert.ThrowsAsync<ResourceNotFoundException>(
            () => service.GetProvidersByClinicIdAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task GetAppointmentsByClinicIdAsync_ForbidsClinicAdminOfAnotherClinic()
    {
        var clinic = Clinic.Create(Guid.NewGuid(), "Clinic", null, null);
        var service = CreateService(
            new FakeClinicRepository { ExistingClinic = clinic },
            currentUser: new TestCurrentUser { AdministeredClinicIds = [Guid.NewGuid()] });

        await Assert.ThrowsAsync<ForbiddenException>(() => service.GetAppointmentsByClinicIdAsync(clinic.Id));
    }

    [Fact]
    public async Task GetAppointmentsByClinicIdAsync_AllowsClinicAdminOfThatClinic()
    {
        var clinic = Clinic.Create(Guid.NewGuid(), "Clinic", null, null);
        var service = CreateService(
            new FakeClinicRepository { ExistingClinic = clinic },
            currentUser: new TestCurrentUser { AdministeredClinicIds = [clinic.Id] });

        var result = await service.GetAppointmentsByClinicIdAsync(clinic.Id);

        Assert.Empty(result);
    }

    [Fact]
    public async Task GetAllClinicsAsync_CountsVerifiedProvidersPerClinic()
    {
        var riverside = Clinic.Create(Guid.NewGuid(), "Riverside", "1 River Road", "555-0100");
        var hillside = Clinic.Create(Guid.NewGuid(), "Hillside", "2 Hill Road", "555-0101");
        var empty = Clinic.Create(Guid.NewGuid(), "Empty", "3 Field Road", "555-0102");
        var providers = new FakeProviderRepository();
        providers.Providers.Add(Provider.Create(Guid.NewGuid(), riverside.Id, "Ada", "Lovelace", "Computing"));
        providers.Providers.Add(Provider.Create(Guid.NewGuid(), riverside.Id, "Alan", "Turing", "Computing"));
        providers.Providers.Add(Provider.Create(Guid.NewGuid(), hillside.Id, "Grace", "Hopper", "Navy"));
        var clinics = new FakeClinicRepository();
        clinics.AllClinics.AddRange([riverside, hillside, empty]);
        var service = CreateService(clinics, providers);

        var result = (await service.GetAllClinicsAsync()).ToDictionary(clinic => clinic.Name);

        Assert.Equal(2, result["Riverside"].ProviderCount);
        Assert.Equal(1, result["Hillside"].ProviderCount);
        Assert.Equal(0, result["Empty"].ProviderCount);
        Assert.Equal("1 River Road", result["Riverside"].Address);
    }

    [Fact]
    public async Task SearchClinicsAsync_IncludesProviderCountOnEachItem()
    {
        var riverside = Clinic.Create(Guid.NewGuid(), "Riverside", "1 River Road", "555-0100");
        var providers = new FakeProviderRepository();
        providers.Providers.Add(Provider.Create(Guid.NewGuid(), riverside.Id, "Ada", "Lovelace", "Computing"));
        var clinics = new FakeClinicRepository();
        clinics.AllClinics.Add(riverside);
        var service = CreateService(clinics, providers);

        var page = await service.SearchClinicsAsync(new PageQuery());

        Assert.Equal(1, page.TotalCount);
        Assert.Equal(riverside.Id, page.Items.Single().Id);
        Assert.Equal(1, page.Items.Single().ProviderCount);
    }

    private static ClinicService CreateService(
        FakeClinicRepository clinicRepository,
        FakeProviderRepository? providerRepository = null,
        FakeAppointmentRepository? appointmentRepository = null,
        TestCurrentUser? currentUser = null)
    {
        var providers = providerRepository ?? new FakeProviderRepository();
        return new(
            clinicRepository,
            providers,
            providers,
            appointmentRepository ?? new FakeAppointmentRepository(),
            new ClinicAccessPolicy(currentUser ?? new TestCurrentUser { Roles = ["admin"] }));
    }
}
