using ClinicManagement.Domain.Entities;

namespace ClinicManagement.Application.Authorization;

/// <summary>The subset of a patient's appointments that the signed-in user may see in the patient summary.</summary>
public sealed class PatientSummaryScope
{
    public static readonly PatientSummaryScope All = new(_ => true);

    private readonly Func<Appointment, bool> _includes;

    private PatientSummaryScope(Func<Appointment, bool> includes) => _includes = includes;

    public static PatientSummaryScope ForClinics(IReadOnlySet<Guid> clinicIds) =>
        new(appointment => clinicIds.Contains(appointment.Provider.ClinicId));

    public static PatientSummaryScope ForProvider(Guid providerId) =>
        new(appointment => appointment.ProviderId == providerId);

    public bool Includes(Appointment appointment) => _includes(appointment);
}
