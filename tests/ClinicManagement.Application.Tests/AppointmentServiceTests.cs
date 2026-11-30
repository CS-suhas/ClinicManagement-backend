using ClinicManagement.Application.Authorization;
using ClinicManagement.Application.Models;
using ClinicManagement.Application.Services;
using ClinicManagement.Application.Common.Exceptions;
using ClinicManagement.Application.Common.Settings;
using ClinicManagement.Application.Repositories;
using ClinicManagement.Application.Scheduling;
using ClinicManagement.Domain.Entities;
using ClinicManagement.Domain.Enums;
using ClinicManagement.Domain.Exceptions;
using AppointmentSearchQuery = ClinicManagement.Application.Models.AppointmentSearchQuery;

using static ClinicManagement.Application.Tests.AppointmentTestDoubles;

namespace ClinicManagement.Application.Tests;

public class AppointmentServiceTests
{
    [Fact]
    public async Task AddAppointmentAsync_CreatesRequestedAppointment()
    {
        var repository = new FakeAppointmentRepository();
        var service = CreateService(repository, new FakePatientRepository { Exists = true });

        await service.AddAppointmentAsync(CreateRequest(CurrentTime.AddMinutes(20)));

        Assert.Equal(AppointmentStatus.REQUESTED, repository.AddedAppointment?.Status);
    }

    [Fact]
    public async Task AddAppointmentAsync_RejectsProviderThatIsNotVerified()
    {
        var repository = new FakeAppointmentRepository();
        var pending = Provider.Register(Guid.NewGuid(), Guid.NewGuid(), "New", "Doctor", "General");
        var service = CreateService(
            repository,
            new FakePatientRepository { Exists = true },
            providerRepository: new FakeProviderRepository { ConfiguredProvider = pending });

        await Assert.ThrowsAsync<ProviderNotAcceptingAppointmentsException>(
            () => service.AddAppointmentAsync(
                CreateRequest(CurrentTime.AddMinutes(20)) with { ProviderId = pending.Id }));

        Assert.Null(repository.AddedAppointment);
    }

    [Fact]
    public async Task AddAppointmentAsync_ThrowsNotFoundForUnknownProvider()
    {
        var repository = new FakeAppointmentRepository();
        var service = CreateService(
            repository,
            new FakePatientRepository { Exists = true },
            providerRepository: new FakeProviderRepository { ProviderMissing = true });

        await Assert.ThrowsAsync<ResourceNotFoundException>(
            () => service.AddAppointmentAsync(CreateRequest(CurrentTime.AddMinutes(20))));

        Assert.Null(repository.AddedAppointment);
    }

    [Fact]
    public async Task AddAppointmentAsync_PersistsRequestWithInjectedTime()
    {
        var repository = new FakeAppointmentRepository();
        var request = CreateRequest(CurrentTime.AddMinutes(20));
        var service = CreateService(
            repository,
            new FakePatientRepository { Exists = true },
            currentUser: PatientUser(request.PatientId));

        var result = await service.AddAppointmentAsync(request);

        Assert.Equal(request.Id, result);
        Assert.NotNull(repository.AddedAppointment);
        Assert.Equal(request.Id, repository.AddedAppointment.Id);
        Assert.Equal(request.PatientId, repository.AddedAppointment.PatientId);
        Assert.Equal(request.ProviderId, repository.AddedAppointment.ProviderId);
        Assert.Equal(request.AppointmentDateTime, repository.AddedAppointment.AppointmentDateTime);
    }

    [Fact]
    public async Task AddAppointmentAsync_RejectsAppointmentAtCurrentTime()
    {
        var repository = new FakeAppointmentRepository();
        var patientRepository = new FakePatientRepository { Exists = true };
        var service = CreateService(repository, patientRepository);

        var exception = await Assert.ThrowsAsync<DomainValidationException>(
            () => service.AddAppointmentAsync(CreateRequest(CurrentTime)));

        Assert.Equal("appointmentDateTime", exception.PropertyName);
        Assert.Equal(0, patientRepository.PatientLookupCount);
        Assert.Null(repository.AddedAppointment);
    }

    [Fact]
    public async Task AddAppointmentAsync_RejectsEmptyGuidBeforeRepositoryCalls()
    {
        var repository = new FakeAppointmentRepository();
        var patientRepository = new FakePatientRepository { Exists = true };
        var service = CreateService(repository, patientRepository);

        var exception = await Assert.ThrowsAsync<DomainValidationException>(
            () => service.AddAppointmentAsync(CreateRequest(CurrentTime.AddHours(1)) with { ProviderId = Guid.Empty }));

        Assert.Equal("providerId", exception.PropertyName);
        Assert.Equal(0, patientRepository.PatientLookupCount);
        Assert.Equal(0, repository.ProviderAppointmentLookupCount);
    }

    [Theory]
    [InlineData(7, 59)]
    [InlineData(15, 41)]
    [InlineData(23, 50)]
    public async Task AddAppointmentAsync_RejectsAppointmentsOutsideClinicHours(int hour, int minute)
    {
        var repository = new FakeAppointmentRepository();
        var service = CreateService(repository, new FakePatientRepository { Exists = true });
        var appointmentDateTime = new DateTimeOffset(2030, 1, 2, hour, minute, 0, TimeSpan.Zero);

        await Assert.ThrowsAsync<AppointmentOutsideClinicHoursException>(
            () => service.AddAppointmentAsync(CreateRequest(appointmentDateTime)));

        Assert.Null(repository.AddedAppointment);
    }

    [Theory]
    [InlineData(8, 0)]
    [InlineData(15, 40)]
    public async Task AddAppointmentAsync_AcceptsStartAtOpeningAndEndAtClosing(int hour, int minute)
    {
        var repository = new FakeAppointmentRepository();
        var service = CreateService(repository, new FakePatientRepository { Exists = true });
        var appointmentDateTime = new DateTimeOffset(2030, 1, 2, hour, minute, 0, TimeSpan.Zero);

        await service.AddAppointmentAsync(CreateRequest(appointmentDateTime));

        Assert.Equal(appointmentDateTime, repository.AddedAppointment?.AppointmentDateTime);
    }

    [Theory]
    [InlineData(8, 0)]
    [InlineData(15, 40)]
    public async Task UpdateAppointmentAsync_AcceptsStartAtOpeningAndEndAtClosing(int hour, int minute)
    {
        var request = CreateRequest(new DateTimeOffset(2030, 1, 2, hour, minute, 0, TimeSpan.Zero));
        var repository = new FakeAppointmentRepository
        {
            AppointmentById = CreateExistingAppointment(
                request.ProviderId,
                request.PatientId,
                CurrentTime.AddHours(2),
                request.Id)
        };
        var service = CreateService(repository, new FakePatientRepository());

        await service.UpdateAppointmentAsync(request);

        Assert.Equal(request.AppointmentDateTime, repository.UpdatedAppointment?.AppointmentDateTime);
    }

    [Fact]
    public async Task UpdateAppointmentAsync_RejectsStartBeforeClinicOpening()
    {
        var request = CreateRequest(new DateTimeOffset(2030, 1, 2, 7, 59, 0, TimeSpan.Zero));
        var repository = new FakeAppointmentRepository
        {
            AppointmentById = CreateExistingAppointment(
                request.ProviderId,
                request.PatientId,
                CurrentTime.AddHours(2),
                request.Id)
        };
        var service = CreateService(repository, new FakePatientRepository());

        await Assert.ThrowsAsync<AppointmentOutsideClinicHoursException>(
            () => service.UpdateAppointmentAsync(request));

        Assert.Null(repository.UpdatedAppointment);
    }

    [Fact]
    public async Task AddAppointmentAsync_RejectsOverlappingProviderAppointment()
    {
        var request = CreateRequest(CurrentTime.AddHours(2));
        var repository = new FakeAppointmentRepository();
        repository.ProviderAppointments.Add(
            CreateExistingAppointment(request.ProviderId, request.PatientId, request.AppointmentDateTime.AddMinutes(19)));
        var service = CreateService(repository, new FakePatientRepository { Exists = true });

        var exception = await Assert.ThrowsAsync<ProviderAppointmentOverlapException>(
            () => service.AddAppointmentAsync(request));

        Assert.Equal(request.ProviderId, exception.ProviderId);
        Assert.Null(repository.AddedAppointment);
    }

    [Fact]
    public async Task AddAppointmentAsync_AllowsAppointmentsExactlyDurationApart()
    {
        var request = CreateRequest(CurrentTime.AddHours(2));
        var repository = new FakeAppointmentRepository();
        repository.ProviderAppointments.Add(
            CreateExistingAppointment(request.ProviderId, request.PatientId, request.AppointmentDateTime.AddMinutes(20)));
        var service = CreateService(repository, new FakePatientRepository { Exists = true });

        await service.AddAppointmentAsync(request);

        Assert.NotNull(repository.AddedAppointment);
    }

    [Fact]
    public async Task AddAppointmentAsync_RejectsMissingPatientWithoutSaving()
    {
        var repository = new FakeAppointmentRepository();
        var service = CreateService(repository, new FakePatientRepository { Exists = false });

        await Assert.ThrowsAsync<ResourceNotFoundException>(
            () => service.AddAppointmentAsync(CreateRequest(CurrentTime.AddHours(1))));

        Assert.Null(repository.AddedAppointment);
    }

    [Fact]
    public async Task UpdateAppointmentAsync_ChecksOverlapAgainstRequestedTime()
    {
        var request = CreateRequest(CurrentTime.AddHours(4).AddMinutes(5));
        var repository = new FakeAppointmentRepository
        {
            AppointmentById = CreateExistingAppointment(
                request.ProviderId,
                request.PatientId,
                CurrentTime.AddHours(2),
                request.Id)
        };
        repository.ProviderAppointments.Add(
            CreateExistingAppointment(request.ProviderId, request.PatientId, CurrentTime.AddHours(4)));
        var service = CreateService(repository, new FakePatientRepository());

        var exception = await Assert.ThrowsAsync<ProviderAppointmentOverlapException>(
            () => service.UpdateAppointmentAsync(request));

        Assert.Equal(request.ProviderId, exception.ProviderId);
        Assert.Null(repository.UpdatedAppointment);
    }

    [Fact]
    public async Task UpdateAppointmentAsync_ChecksOverlapWhenProviderChanges()
    {
        var oldProviderId = Guid.NewGuid();
        var request = CreateRequest(CurrentTime.AddHours(4));
        var repository = new FakeAppointmentRepository
        {
            AppointmentById = CreateExistingAppointment(
                oldProviderId,
                request.PatientId,
                request.AppointmentDateTime,
                request.Id)
        };
        repository.ProviderAppointments.Add(
            CreateExistingAppointment(
                request.ProviderId,
                request.PatientId,
                request.AppointmentDateTime.AddMinutes(10)));
        var service = CreateService(repository, new FakePatientRepository());

        await Assert.ThrowsAsync<ProviderAppointmentOverlapException>(
            () => service.UpdateAppointmentAsync(request));

        Assert.Null(repository.UpdatedAppointment);
    }

    [Fact]
    public async Task UpdateAppointmentAsync_ExcludesAppointmentBeingUpdated()
    {
        var request = CreateRequest(CurrentTime.AddHours(4));
        var existingAppointment = CreateExistingAppointment(
            request.ProviderId,
            request.PatientId,
            CurrentTime.AddHours(2),
            request.Id);
        var repository = new FakeAppointmentRepository
        {
            AppointmentById = existingAppointment
        };
        repository.ProviderAppointments.Add(existingAppointment);
        var service = CreateService(repository, new FakePatientRepository());

        var result = await service.UpdateAppointmentAsync(request);

        Assert.Equal(request.Id, result);
        Assert.NotNull(repository.UpdatedAppointment);
        Assert.Equal(request.AppointmentDateTime, repository.UpdatedAppointment.AppointmentDateTime);
    }

    [Fact]
    public async Task GetRelatedResourcesByAppointmentIdAsync_ReturnsPatientProviderAndClinic()
    {
        var clinic = Clinic.Create(Guid.NewGuid(), "Test clinic", "Address", "555-0101");
        var patient = Patient.Create(
            Guid.NewGuid(),
            "Ada",
            "Lovelace",
            new DateOnly(1985, 12, 10),
            "ada@example.com",
            "555-0100");
        var provider = Provider.Create(Guid.NewGuid(), clinic.Id, "Grace", "Hopper", "Computing");
        var appointment = Appointment.Create(
            Guid.NewGuid(),
            CurrentTime.AddHours(2),
            "Checkup",
            patient,
            provider,
            CurrentTime);
        var service = CreateService(
            new FakeAppointmentRepository { AppointmentById = appointment },
            new FakePatientRepository(),
            new FakeClinicRepository { ExistingClinic = clinic },
            providerRepository: new FakeProviderRepository { ConfiguredProvider = provider },
            currentUser: PatientUser(patient.Id));

        var appointmentPatient = await service.GetPatientByAppointmentIdAsync(appointment.Id);
        var appointmentProvider = await service.GetProviderByAppointmentIdAsync(appointment.Id);
        var appointmentClinic = await service.GetClinicByAppointmentIdAsync(appointment.Id);

        Assert.Equal(patient.Id, appointmentPatient.Id);
        Assert.Equal(provider.Id, appointmentProvider.Id);
        Assert.Equal(clinic.Id, appointmentProvider.ClinicId);
        Assert.Equal(clinic.Id, appointmentClinic.Id);
    }

    [Fact]
    public async Task GetPatientByAppointmentIdAsync_ThrowsWhenAppointmentDoesNotExist()
    {
        var service = CreateService(new FakeAppointmentRepository(), new FakePatientRepository());

        await Assert.ThrowsAsync<ResourceNotFoundException>(
            () => service.GetPatientByAppointmentIdAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task UpdateAppointmentAsync_RejectsAppointmentEndingAfterClinicClosingTime()
    {
        var request = CreateRequest(new DateTimeOffset(2030, 1, 2, 15, 41, 0, TimeSpan.Zero));
        var repository = new FakeAppointmentRepository
        {
            AppointmentById = CreateExistingAppointment(
                request.ProviderId,
                request.PatientId,
                CurrentTime.AddHours(2),
                request.Id)
        };
        var service = CreateService(repository, new FakePatientRepository());

        await Assert.ThrowsAsync<AppointmentOutsideClinicHoursException>(
            () => service.UpdateAppointmentAsync(request));

        Assert.Null(repository.UpdatedAppointment);
    }

    [Fact]
    public async Task GetProviderByAppointmentIdAsync_IncludesTheProvidersClinicName()
    {
        var clinic = Clinic.Create(Guid.NewGuid(), "Riverside Clinic", "1 River Road", "555-0100");
        var provider = Provider.Create(Guid.NewGuid(), "Alan", "Turing", "Computing", clinic);
        var appointment = CreateExistingAppointment(provider.Id, Guid.NewGuid(), CurrentTime.AddHours(2));
        var service = CreateService(
            new FakeAppointmentRepository { AppointmentById = appointment },
            new FakePatientRepository(),
            providerRepository: new FakeProviderRepository { ConfiguredProvider = provider },
            currentUser: new TestCurrentUser { Roles = ["admin"] });

        var result = await service.GetProviderByAppointmentIdAsync(appointment.Id);

        Assert.Equal("Riverside Clinic", result.ClinicName);
    }

    private static AppointmentService CreateService(
        FakeAppointmentRepository appointmentRepository,
        FakePatientRepository patientRepository,
        FakeClinicRepository? clinicRepository = null,
        FakeProviderRepository? providerRepository = null,
        TestCurrentUser? currentUser = null) =>
        new(
            appointmentRepository,
            appointmentRepository,
            appointmentRepository,
            patientRepository,
            clinicRepository ?? new FakeClinicRepository(),
            providerRepository ?? new FakeProviderRepository(),
            new AppointmentAccessPolicy(currentUser ?? new TestCurrentUser { Patient = DefaultPatient }),
            new AppointmentSchedulingPolicy(Settings, appointmentRepository),
            new FixedTimeProvider(CurrentTime));

    private static readonly ClinicManagementSettings Settings = new() { DefaultAppointmentDurationMinutes = 20 };

    [Fact]
    public async Task AddAppointmentAsync_BooksForSignedInPatientIgnoringRequestPatientId()
    {
        var repository = new FakeAppointmentRepository();
        var callerId = Guid.NewGuid();
        var service = CreateService(
            repository,
            new FakePatientRepository { Exists = true },
            currentUser: PatientUser(callerId));

        await service.AddAppointmentAsync(CreateRequest(CurrentTime.AddMinutes(20)));

        Assert.Equal(callerId, repository.AddedAppointment?.PatientId);
    }

    [Fact]
    public async Task AddAppointmentAsync_RejectsCallerWhoIsNotAPatient()
    {
        var repository = new FakeAppointmentRepository();
        var service = CreateService(
            repository,
            new FakePatientRepository { Exists = true },
            currentUser: new TestCurrentUser());

        await Assert.ThrowsAsync<ForbiddenException>(
            () => service.AddAppointmentAsync(CreateRequest(CurrentTime.AddMinutes(20))));

        Assert.Null(repository.AddedAppointment);
    }

    [Fact]
    public async Task GetAppointmentByIdAsync_RejectsUnrelatedPatient()
    {
        var request = CreateRequest(CurrentTime.AddHours(2));
        var repository = new FakeAppointmentRepository
        {
            AppointmentById = CreateExistingAppointment(request.ProviderId, request.PatientId, CurrentTime.AddHours(2), request.Id)
        };
        var service = CreateService(repository, new FakePatientRepository(), currentUser: PatientUser(Guid.NewGuid()));

        await Assert.ThrowsAsync<ForbiddenException>(() => service.GetAppointmentByIdAsync(request.Id));
    }

    [Fact]
    public async Task GetAppointmentByIdAsync_AllowsClinicAdminOfTheProvidersClinic()
    {
        var request = CreateRequest(CurrentTime.AddHours(2));
        var appointment = CreateExistingAppointment(request.ProviderId, request.PatientId, CurrentTime.AddHours(2), request.Id);
        var repository = new FakeAppointmentRepository { AppointmentById = appointment };
        var currentUser = new TestCurrentUser { AdministeredClinicIds = [appointment.Provider.ClinicId] };
        var service = CreateService(repository, new FakePatientRepository(), currentUser: currentUser);

        var result = await service.GetAppointmentByIdAsync(request.Id);

        Assert.Equal(request.Id, result.Id);
    }

    [Fact]
    public async Task GetAppointmentByIdAsync_ForbidsClinicAdminOfAnotherClinic()
    {
        var request = CreateRequest(CurrentTime.AddHours(2));
        var repository = new FakeAppointmentRepository
        {
            AppointmentById = CreateExistingAppointment(request.ProviderId, request.PatientId, CurrentTime.AddHours(2), request.Id)
        };
        var currentUser = new TestCurrentUser { AdministeredClinicIds = [Guid.NewGuid()] };
        var service = CreateService(repository, new FakePatientRepository(), currentUser: currentUser);

        await Assert.ThrowsAsync<ForbiddenException>(() => service.GetAppointmentByIdAsync(request.Id));
    }

    [Fact]
    public async Task GetAppointmentByIdAsync_AllowsAdministratorForAnyAppointment()
    {
        var request = CreateRequest(CurrentTime.AddHours(2));
        var repository = new FakeAppointmentRepository
        {
            AppointmentById = CreateExistingAppointment(request.ProviderId, request.PatientId, CurrentTime.AddHours(2), request.Id)
        };
        var service = CreateService(repository, new FakePatientRepository(), currentUser: new TestCurrentUser { Roles = ["admin"] });

        var result = await service.GetAppointmentByIdAsync(request.Id);

        Assert.Equal(request.Id, result.Id);
    }

    [Fact]
    public async Task GetAppointmentByIdAsync_RequiresSignedInUser()
    {
        var request = CreateRequest(CurrentTime.AddHours(2));
        var repository = new FakeAppointmentRepository
        {
            AppointmentById = CreateExistingAppointment(request.ProviderId, request.PatientId, CurrentTime.AddHours(2), request.Id)
        };
        var anonymous = new TestCurrentUser { IsAuthenticated = false, Subject = null };
        var service = CreateService(repository, new FakePatientRepository(), currentUser: anonymous);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.GetAppointmentByIdAsync(request.Id));
    }

    [Fact]
    public async Task SearchAppointmentsAsync_PassesProviderIdsToTheRepository()
    {
        var repository = new FakeAppointmentRepository();
        var service = CreateService(repository, new FakePatientRepository(), currentUser: new TestCurrentUser { Roles = ["admin"] });
        var providerIds = new[] { Guid.NewGuid(), Guid.NewGuid() };

        await service.SearchAppointmentsAsync(new AppointmentSearchQuery(ProviderIds: providerIds));

        Assert.Equal(providerIds, repository.SearchedQuery?.ProviderIds);
    }

    [Fact]
    public async Task SearchAppointmentsAsync_ForbidsProviderSearchingOtherProviders()
    {
        var self = Provider.Create(Guid.NewGuid(), Guid.NewGuid(), "Test", "Provider", "General");
        var repository = new FakeAppointmentRepository();
        var service = CreateService(
            repository,
            new FakePatientRepository(),
            currentUser: new TestCurrentUser { Roles = ["doctor"], Provider = self });

        await Assert.ThrowsAsync<ForbiddenException>(
            () => service.SearchAppointmentsAsync(new AppointmentSearchQuery(ProviderIds: [self.Id, Guid.NewGuid()])));

        Assert.Null(repository.SearchedQuery);
    }

    [Fact]
    public async Task SearchAppointmentsAsync_ProviderMayFilterByOwnIdOnly()
    {
        var self = Provider.Create(Guid.NewGuid(), Guid.NewGuid(), "Test", "Provider", "General");
        var repository = new FakeAppointmentRepository();
        var service = CreateService(
            repository,
            new FakePatientRepository(),
            currentUser: new TestCurrentUser { Roles = ["doctor"], Provider = self });

        await service.SearchAppointmentsAsync(new AppointmentSearchQuery(ProviderIds: [self.Id]));

        Assert.Equal(self.Id, repository.SearchedQuery?.ProviderId);
        Assert.Equal(new[] { self.Id }, repository.SearchedQuery?.ProviderIds ?? Array.Empty<Guid>());
    }
}
