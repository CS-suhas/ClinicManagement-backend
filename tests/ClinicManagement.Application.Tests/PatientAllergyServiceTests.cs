using ClinicManagement.Application.Authorization;
using ClinicManagement.Application.Common.Exceptions;
using ClinicManagement.Application.Services;
using ClinicManagement.Domain.Entities;
using ClinicManagement.Domain.Enums;
using ClinicManagement.Domain.Exceptions;
using static ClinicManagement.Application.Tests.PatientTestDoubles;

namespace ClinicManagement.Application.Tests;

public class PatientAllergyServiceTests
{
    [Fact]
    public async Task GetPatientAllergiesAsync_ReturnsAllergyDetailsForThePatient()
    {
        var patient = Patient.Create(
            Guid.NewGuid(),
            "Ada",
            "Lovelace",
            new DateOnly(1985, 12, 10),
            "ada@example.com",
            "555-0100");
        var allergyType = AllergyType.Create(Guid.NewGuid(), "Peanuts");
        var repository = new FakePatientRepository { ExistingPatient = patient };
        var allergies = new FakePatientAllergyRepository();
        allergies.PatientAllergies.Add(
            PatientAllergy.Create(
                Guid.NewGuid(),
                patient,
                allergyType,
                AllergySeverity.SEVERE,
                "Carries an epinephrine auto-injector"));
        var service = CreateService(repository, allergies);

        var result = await service.GetPatientAllergiesAsync(patient.Id);

        var allergy = Assert.Single(result);
        Assert.Equal(allergyType.Id, allergy.AllergyId);
        Assert.Equal("Peanuts", allergy.Name);
        Assert.Equal(AllergySeverity.SEVERE, allergy.Severity);
        Assert.Equal("Carries an epinephrine auto-injector", allergy.Notes);
    }

    [Fact]
    public async Task GetPatientAllergiesAsync_ReturnsEmptyListForPatientWithoutAllergies()
    {
        var patient = Patient.Create(
            Guid.NewGuid(),
            "Ada",
            "Lovelace",
            new DateOnly(1985, 12, 10),
            "ada@example.com",
            "555-0100");
        var service = CreateService(new FakePatientRepository { ExistingPatient = patient });

        var result = await service.GetPatientAllergiesAsync(patient.Id);

        Assert.Empty(result);
    }

    [Fact]
    public async Task GetPatientAllergiesAsync_ThrowsWhenPatientDoesNotExist()
    {
        var service = CreateService(new FakePatientRepository());

        await Assert.ThrowsAsync<ResourceNotFoundException>(
            () => service.GetPatientAllergiesAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task GetPatientAllergiesAsync_RejectsEmptyPatientIdBeforeRepositoryCalls()
    {
        var repository = new FakePatientRepository();
        var service = CreateService(repository);

        await Assert.ThrowsAsync<DomainValidationException>(
            () => service.GetPatientAllergiesAsync(Guid.Empty));

        Assert.Equal(0, repository.PatientLookupCount);
    }

    private static PatientAllergyService CreateService(
        FakePatientRepository repository,
        FakePatientAllergyRepository? allergies = null,
        TestCurrentUser? currentUser = null) =>
        new(
            repository,
            allergies ?? new FakePatientAllergyRepository(),
            new FakeAllergyTypeRepository(),
            new PatientAccessPolicy(currentUser ?? Admin));
}
