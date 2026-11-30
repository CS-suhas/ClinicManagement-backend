using ClinicManagement.Application.Authorization;
using ClinicManagement.Application.Models;
using ClinicManagement.Application.Services;
using ClinicManagement.Application.Common.Exceptions;
using ClinicManagement.Domain.Entities;
using ClinicManagement.Domain.Exceptions;
using static ClinicManagement.Application.Tests.PatientTestDoubles;

namespace ClinicManagement.Application.Tests;

public class PatientServiceTests
{
    [Fact]
    public async Task GetPatientByIdAsync_ThrowsWhenPatientDoesNotExist()
    {
        var service = CreateService(new FakePatientRepository());

        await Assert.ThrowsAsync<ResourceNotFoundException>(
            () => service.GetPatientByIdAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task GetPatientByIdAsync_ReturnsFirstAndLastNameSeparately()
    {
        var patient = Patient.Create(
            Guid.NewGuid(),
            "Ada",
            "Lovelace",
            new DateOnly(1985, 12, 10),
            "ada@example.com",
            "555-0100");
        var service = CreateService(new FakePatientRepository { ExistingPatient = patient });

        var result = await service.GetPatientByIdAsync(patient.Id);

        Assert.Equal("Ada", result.FirstName);
        Assert.Equal("Lovelace", result.LastName);
    }

    [Fact]
    public async Task AddPatientAsync_PersistsTrimmedPatientAndReturnsItsId()
    {
        var repository = new FakePatientRepository();
        var service = CreateService(repository);
        var request = new PatientRequest(
            Guid.NewGuid(),
            "  Ada ",
            " Lovelace  ",
            new DateOnly(1985, 12, 10),
            " 555-0100 ",
            " ada@example.com ");

        var result = await service.AddPatientAsync(request);

        Assert.Equal(request.Id, result);
        Assert.NotNull(repository.AddedPatient);
        Assert.Equal("Ada", repository.AddedPatient.FirstName);
        Assert.Equal("Lovelace", repository.AddedPatient.LastName);
        Assert.Equal("555-0100", repository.AddedPatient.PhoneNumber);
        Assert.Equal("ada@example.com", repository.AddedPatient.Email);
    }

    [Fact]
    public async Task UpdatePatientAsync_ThrowsWhenPatientDoesNotExist()
    {
        var patientId = Guid.NewGuid();
        var repository = new FakePatientRepository();
        var service = CreateService(repository, SignedInPatient(patientId));

        await Assert.ThrowsAsync<ResourceNotFoundException>(
            () => service.UpdatePatientAsync(CreatePatientRequest(patientId)));

        Assert.Null(repository.UpdatedPatient);
    }

    [Fact]
    public async Task UpdatePatientAsync_RejectsInvalidEmailBeforeLookingUpPatient()
    {
        var repository = new FakePatientRepository();
        var service = CreateService(repository);

        var exception = await Assert.ThrowsAsync<DomainValidationException>(
            () => service.UpdatePatientAsync(CreatePatientRequest(Guid.NewGuid()) with { Email = "not-an-email" }));

        Assert.Equal("email", exception.PropertyName);
        Assert.Equal(0, repository.PatientLookupCount);
    }

    [Fact]
    public async Task DeletePatientAsync_ThrowsWhenPatientHasDependentRecords()
    {
        var patient = Patient.Create(
            Guid.NewGuid(),
            "Ada",
            "Lovelace",
            new DateOnly(1985, 12, 10),
            "ada@example.com",
            "555-0100");
        var repository = new FakePatientRepository
        {
            ExistingPatient = patient,
            HasDependentRecords = true
        };
        var service = CreateService(repository);

        await Assert.ThrowsAsync<PatientHasRecordsException>(
            () => service.DeletePatientAsync(patient.Id));

        Assert.Null(repository.DeletedPatientId);
    }

    [Fact]
    public async Task GetAppointmentsByPatientIdAsync_ReturnsPatientAppointments()
    {
        var clinic = Clinic.Create(Guid.NewGuid(), "Clinic", null, null);
        var patient = Patient.Create(
            Guid.NewGuid(),
            "Ada",
            "Lovelace",
            new DateOnly(1985, 12, 10),
            "ada@example.com",
            "555-0100");
        var provider = Provider.Create(Guid.NewGuid(), "Grace", "Hopper", "Computing", clinic);
        var appointment = Appointment.Create(
            Guid.NewGuid(),
            CurrentTime.AddHours(1),
            "Checkup",
            patient,
            provider,
            CurrentTime);
        var appointmentRepository = new FakeAppointmentRepository();
        appointmentRepository.Appointments.Add(appointment);
        var patientRepository = new FakePatientRepository { ExistingPatient = patient };
        var service = new PatientService(
            patientRepository,
            patientRepository,
            appointmentRepository,
            new PatientAccessPolicy(Admin));

        var result = await service.GetAppointmentsByPatientIdAsync(patient.Id);

        var response = Assert.Single(result);
        Assert.Equal(appointment.Id, response.Id);
        Assert.Equal(patient.Id, response.PatientId);
        Assert.Equal(provider.Id, response.ProviderId);
    }

    [Fact]
    public async Task GetPatientByIdAsync_RejectsAnotherPatient()
    {
        var other = Patient.Create(Guid.NewGuid(), "Grace", "Hopper", new DateOnly(1906, 12, 9), "grace@example.com", "555-0102");
        var service = CreateService(
            new FakePatientRepository { ExistingPatient = other },
            SignedInPatient(Guid.NewGuid()));

        await Assert.ThrowsAsync<ForbiddenException>(() => service.GetPatientByIdAsync(other.Id));
    }

    [Fact]
    public async Task GetPatientByIdAsync_AllowsTheSignedInPatient()
    {
        var self = Patient.Create(Guid.NewGuid(), "Ada", "Lovelace", new DateOnly(1985, 12, 10), "ada@example.com", "555-0100");
        var service = CreateService(
            new FakePatientRepository { ExistingPatient = self },
            SignedInPatient(self.Id));

        var result = await service.GetPatientByIdAsync(self.Id);

        Assert.Equal(self.Id, result.Id);
    }

    [Fact]
    public async Task GetAppointmentsByPatientIdAsync_RejectsAnotherPatient()
    {
        var service = CreateService(new FakePatientRepository(), SignedInPatient(Guid.NewGuid()));

        await Assert.ThrowsAsync<ForbiddenException>(() => service.GetAppointmentsByPatientIdAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task UpdatePatientAsync_RejectsAnotherPatientWithoutSaving()
    {
        var existing = Patient.Create(Guid.NewGuid(), "Ada", "Lovelace", new DateOnly(1985, 12, 10), "ada@example.com", "555-0100");
        var repository = new FakePatientRepository { ExistingPatient = existing };
        var service = CreateService(repository, SignedInPatient(Guid.NewGuid()));

        await Assert.ThrowsAsync<ForbiddenException>(() => service.UpdatePatientAsync(CreatePatientRequest(existing.Id)));

        Assert.Null(repository.UpdatedPatient);
    }

    private static PatientRequest CreatePatientRequest(Guid id) =>
        new(id, "Ada", "Lovelace", new DateOnly(1985, 12, 10), "555-0100", "ada@example.com");

    private static readonly DateTimeOffset CurrentTime =
        new(2030, 1, 1, 9, 0, 0, TimeSpan.Zero);

    private static PatientService CreateService(FakePatientRepository repository, TestCurrentUser? currentUser = null)
    {
        var user = currentUser ?? Admin;
        return new(repository, repository, new FakeAppointmentRepository(), new PatientAccessPolicy(user));
    }
}
