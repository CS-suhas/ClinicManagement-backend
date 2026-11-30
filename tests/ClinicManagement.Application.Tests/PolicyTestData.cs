using ClinicManagement.Domain.Entities;

namespace ClinicManagement.Application.Tests;

internal static class PolicyTestData
{
    public static readonly DateTimeOffset Now = new(2030, 1, 1, 9, 0, 0, TimeSpan.Zero);

    public static Patient NewPatient() =>
        Patient.Create(Guid.NewGuid(), "Ada", "Lovelace", new DateOnly(1985, 12, 10), "ada@example.com", "555-0100");

    public static Provider NewProvider(Guid? clinicId = null) =>
        Provider.Create(Guid.NewGuid(), clinicId ?? Guid.NewGuid(), "Grace", "Hopper", "Computing");

    public static Provider NewPendingProvider(Guid? clinicId = null) =>
        Provider.Register(Guid.NewGuid(), clinicId ?? Guid.NewGuid(), "Grace", "Hopper", "Computing");

    public static Appointment NewAppointment(Patient patient, Provider provider) =>
        Appointment.Create(Guid.NewGuid(), Now.AddDays(1), "Checkup", patient, provider, Now);

    public static TestCurrentUser Anonymous() => new() { IsAuthenticated = false, Subject = null };

    public static TestCurrentUser Administrator() => new() { Roles = ["admin"] };
}
