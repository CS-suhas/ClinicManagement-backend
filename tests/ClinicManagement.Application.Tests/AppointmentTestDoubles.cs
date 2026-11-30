using ClinicManagement.Application.Models;
using ClinicManagement.Application.Repositories;
using ClinicManagement.Domain.Entities;
using ClinicManagement.Domain.Enums;

namespace ClinicManagement.Application.Tests;

/// <summary>Hand-written fakes and builders shared by the appointment service tests.</summary>
internal static class AppointmentTestDoubles
{
    internal static readonly DateTimeOffset CurrentTime = new(2030, 1, 1, 9, 0, 0, TimeSpan.Zero);

    internal static readonly Patient DefaultPatient = Patient.Create(
        Guid.NewGuid(),
        "Ada",
        "Lovelace",
        new DateOnly(1985, 12, 10),
        "ada@example.com",
        "555-0100");

    internal static TestCurrentUser PatientUser(Guid patientId) =>
        new()
        {
            Patient = Patient.Create(patientId, "Ada", "Lovelace", new DateOnly(1985, 12, 10), "ada@example.com", "555-0100")
        };

    internal static TestCurrentUser ProviderUser(Guid providerId) =>
        new() { Provider = Provider.Create(providerId, Guid.NewGuid(), "Grace", "Hopper", "Computing") };

    internal static AppointmentRequest CreateRequest(DateTimeOffset appointmentDateTime) =>
        new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), appointmentDateTime, "Checkup");

    internal static Appointment CreateExistingAppointment(
        Guid providerId,
        Guid patientId,
        DateTimeOffset appointmentDateTime,
        Guid? appointmentId = null)
    {
        var patient = Patient.Create(
            patientId,
            "Test",
            "Patient",
            new DateOnly(1980, 1, 1),
            "patient@example.com",
            "555-0100");
        var clinic = Clinic.Create(Guid.NewGuid(), "Test clinic", null, "555-0101");
        var provider = Provider.Create(providerId, "Test", "Provider", "General", clinic);

        return Appointment.Create(
            appointmentId ?? Guid.NewGuid(),
            appointmentDateTime,
            "Checkup",
            patient,
            provider,
            CurrentTime);
    }

    internal sealed class FixedTimeProvider(DateTimeOffset currentTime) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => currentTime;
    }

    internal sealed class FakePatientRepository : IPatientRepository
    {
        public Task<IReadOnlyDictionary<Guid, ClinicManagement.Application.Models.PatientAllergySummary>> GetAllergySummariesAsync(
            IReadOnlyCollection<Guid>? patientIds) => throw new NotSupportedException();

        public Task<Patient?> GetByUserIdAsync(Guid userId) => Task.FromResult<Patient?>(null);
        public bool Exists { get; init; }
        public int PatientLookupCount { get; private set; }

        public Task<bool> PatientExistsAsync(Guid patientId)
        {
            PatientLookupCount++;
            return Task.FromResult(Exists);
        }
        public Task<Patient?> GetPatientByIdAsync(Guid patientId) => Task.FromResult<Patient?>(null);
        public Task<IEnumerable<Patient>> GetAllPatientsAsync() =>
            Task.FromResult<IEnumerable<Patient>>(Array.Empty<Patient>());
        public Task<Guid> AddPatientAsync(Patient patient) => Task.FromResult(patient.Id);
        public Task<Guid> UpdatePatientAsync(Patient patient) => Task.FromResult(patient.Id);
        public Task<Guid> DeletePatientAsync(Guid patientId) => Task.FromResult(patientId);
        public Task<bool> HasDependentRecordsAsync(Guid patientId) => Task.FromResult(false);
        public Task<IEnumerable<PatientAllergy>> GetAllergiesByPatientIdAsync(Guid patientId) =>
            Task.FromResult<IEnumerable<PatientAllergy>>(Array.Empty<PatientAllergy>());
        public Task<(IReadOnlyList<Patient> Items, int TotalCount)> SearchPatientsAsync(
            ClinicManagement.Application.Models.PageQuery query,
            int offset) => throw new NotSupportedException();
        public Task<(IReadOnlyList<PatientAllergy> Items, int TotalCount)> SearchPatientAllergiesAsync(
            Guid patientId,
            ClinicManagement.Application.Models.PageQuery query,
            int offset) => throw new NotSupportedException();
        public Task<(IReadOnlyList<AllergyType> Items, int TotalCount)> GetSelectableAllergyTypesAsync(
            Guid patientId,
            Guid? selectedAllergyId,
            ClinicManagement.Application.Models.PageQuery query,
            int offset) =>
            throw new NotSupportedException();
        public Task<Guid> UpsertPatientAllergyAsync(
            Guid patientId,
            Guid allergyId,
            ClinicManagement.Domain.Enums.AllergySeverity severity,
            string? notes) => throw new NotSupportedException();
        public Task<Guid> DeletePatientAllergyAsync(Guid patientId, Guid allergyId) =>
            throw new NotSupportedException();
    }

    internal sealed class FakeAppointmentRepository : IAppointmentRepository
    {
        public List<DateTimeOffset> ActiveStartTimes { get; } = [];
        public (DateTimeOffset Start, DateTimeOffset End)? ActiveStartTimeRange { get; private set; }

        public Task<IReadOnlyList<DateTimeOffset>> GetActiveStartTimesInRangeAsync(
            Guid providerId,
            DateTimeOffset start,
            DateTimeOffset end)
        {
            ActiveStartTimeRange = (start, end);
            return Task.FromResult<IReadOnlyList<DateTimeOffset>>(
                ActiveStartTimes.Where(time => time >= start && time < end).OrderBy(time => time).ToList());
        }

        public bool StatusChangeSucceeds { get; init; } = true;
        public (AppointmentStatus Expected, AppointmentStatus Next)? StatusChange { get; private set; }

        public Task<bool> TryUpdateStatusAsync(
            Guid appointmentId,
            AppointmentStatus expected,
            AppointmentStatus next)
        {
            if (StatusChangeSucceeds) StatusChange = (expected, next);
            return Task.FromResult(StatusChangeSucceeds);
        }
        public List<ClinicManagement.Application.Models.AppointmentListResponse> ProviderAppointmentsInRange { get; } = [];
        public (DateTimeOffset Start, DateTimeOffset End, bool IncludeInactive)? ProviderAppointmentsRequest { get; private set; }

        public Task<IReadOnlyList<ClinicManagement.Application.Models.AppointmentListResponse>>
            GetProviderAppointmentsInRangeAsync(
                Guid providerId,
                DateTimeOffset start,
                DateTimeOffset end,
                bool includeInactive)
        {
            ProviderAppointmentsRequest = (start, end, includeInactive);
            return Task.FromResult<IReadOnlyList<ClinicManagement.Application.Models.AppointmentListResponse>>(
                ProviderAppointmentsInRange.ToList());
        }
        public List<Appointment> ProviderAppointments { get; } = [];
        public Appointment? AppointmentById { get; init; }
        public Appointment? AddedAppointment { get; private set; }
        public Appointment? UpdatedAppointment { get; private set; }
        public int ProviderAppointmentLookupCount { get; private set; }
        public int OverlapLookupCount { get; private set; }
        public (Guid ProviderId, DateTimeOffset Start, DateTimeOffset End, Guid? ExcludedAppointmentId)? LastOverlapQuery { get; private set; }

        public Task<Appointment?> GetAppointmentByIdAsync(Guid appointmentId) =>
            Task.FromResult(AppointmentById?.Id == appointmentId ? AppointmentById : null);

        public Task<IEnumerable<Appointment>> GetAllAppointmentsAsync() =>
            Task.FromResult<IEnumerable<Appointment>>(Array.Empty<Appointment>());

        public Task<Guid> AddAppointmentAsync(Appointment appointment, Guid patientId, Guid providerId)
        {
            AddedAppointment = appointment;
            return Task.FromResult(appointment.Id);
        }

        public Task<Guid> UpdateAppointmentAsync(Appointment appointment, Guid patientId, Guid providerId)
        {
            UpdatedAppointment = appointment;
            return Task.FromResult(appointment.Id);
        }

        public Task<Guid> DeleteAppointmentAsync(Guid appointmentId) => Task.FromResult(appointmentId);

        public Task<IEnumerable<Appointment>> GetAppointmentsByProviderIdAsync(Guid providerId)
        {
            ProviderAppointmentLookupCount++;
            return Task.FromResult<IEnumerable<Appointment>>(ProviderAppointments);
        }

        public Task<IEnumerable<Appointment>> GetAppointmentsByPatientIdAsync(Guid patientId) =>
            Task.FromResult<IEnumerable<Appointment>>(Array.Empty<Appointment>());

        public Task<IEnumerable<Appointment>> GetAppointmentsByClinicIdAsync(Guid clinicId) =>
            Task.FromResult<IEnumerable<Appointment>>(Array.Empty<Appointment>());
        public ClinicManagement.Application.Models.AppointmentSearchQuery? SearchedQuery { get; private set; }

        public Task<(IReadOnlyList<ClinicManagement.Application.Models.AppointmentListResponse> Items, int TotalCount)>
            SearchAppointmentsAsync(ClinicManagement.Application.Models.AppointmentSearchQuery query, int offset)
        {
            SearchedQuery = query;
            return Task.FromResult<(IReadOnlyList<ClinicManagement.Application.Models.AppointmentListResponse>, int)>(
                ([], 0));
        }
        public Task<IReadOnlyList<ClinicManagement.Application.Models.AppointmentListResponse>>
            GetUpcomingAppointmentsAsync(DateTimeOffset from, int count) => throw new NotSupportedException();
        public Task<bool> HasProviderAppointmentOverlapAsync(
            Guid providerId,
            DateTimeOffset appointmentStart,
            DateTimeOffset appointmentEnd,
            Guid? excludedAppointmentId)
        {
            OverlapLookupCount++;
            LastOverlapQuery = (providerId, appointmentStart, appointmentEnd, excludedAppointmentId);
            return Task.FromResult(ProviderAppointments.Any(appointment =>
                appointment.ProviderId == providerId
                && appointment.Id != excludedAppointmentId
                && appointment.AppointmentDateTime > appointmentStart
                && appointment.AppointmentDateTime < appointmentEnd));
        }
    }

    internal sealed class FakeProviderRepository : IProviderRepository
    {
        public Task<IReadOnlyDictionary<Guid, int>> GetVerifiedProviderCountsByClinicAsync() =>
            throw new NotSupportedException();
        public Task<(IReadOnlyList<ClinicManagement.Application.Models.ProviderPatientRosterItem> Items, int TotalCount)>
            SearchPatientRosterAsync(
                Guid providerId,
                ClinicManagement.Application.Models.PageQuery query,
                int offset,
                DateTimeOffset now) => throw new NotSupportedException();
        public Task<Provider?> GetByUserIdAsync(Guid userId) => Task.FromResult<Provider?>(null);
        public Provider? ConfiguredProvider { get; init; }
        public bool ProviderMissing { get; init; }

        public Task<Provider?> GetProviderByIdAsync(Guid providerId) =>
            Task.FromResult(ProviderMissing
                ? null
                : ConfiguredProvider ?? Provider.Create(providerId, Guid.NewGuid(), "Test", "Provider", "General"));
        public Task<IEnumerable<Provider>> GetAllProvidersAsync() => throw new NotSupportedException();
        public Task<Guid> AddProviderAsync(Provider request, Guid clinicId) => throw new NotSupportedException();
        public Task<Guid> UpdateProviderAsync(Provider request, Guid clinicId) => throw new NotSupportedException();
        public Task<Guid> DeleteProviderAsync(Guid providerId) => throw new NotSupportedException();
        public Task<bool> HasAppointmentsAsync(Guid providerId) => throw new NotSupportedException();
        public Task<IEnumerable<Provider>> GetProvidersByClinicIdAsync(Guid clinicId) =>
            throw new NotSupportedException();
        public Task<(IReadOnlyList<Provider> Items, int TotalCount)> SearchProvidersAsync(
            ClinicManagement.Application.Models.PageQuery query,
            int offset,
            Guid? clinicId,
            ClinicManagement.Domain.Enums.ProviderVerificationStatus? verificationStatus = null) =>
            throw new NotSupportedException();
        public Task<(IReadOnlyList<Provider> Items, int TotalCount)> SearchPublicProvidersAsync(
            ClinicManagement.Application.Models.PageQuery query,
            int offset,
            Guid? clinicId) => throw new NotSupportedException();
        public Task<bool> TryUpdateVerificationStatusAsync(
            Guid providerId,
            ClinicManagement.Domain.Enums.ProviderVerificationStatus expected,
            ClinicManagement.Domain.Enums.ProviderVerificationStatus next) => throw new NotSupportedException();
    }

    internal sealed class FakeClinicRepository : IClinicRepository
    {
        public Clinic? ExistingClinic { get; init; }

        public Task<Clinic?> GetClinicByIdAsync(Guid clinicId) =>
            Task.FromResult(ExistingClinic?.Id == clinicId ? ExistingClinic : null);
        public Task<IEnumerable<Clinic>> GetAllClinicsAsync() =>
            Task.FromResult<IEnumerable<Clinic>>(Array.Empty<Clinic>());
        public Task<Guid> AddClinicAsync(Clinic clinic) => Task.FromResult(clinic.Id);
        public Task<Guid> UpdateClinicAsync(Clinic clinic) => Task.FromResult(clinic.Id);
        public Task<Guid> DeleteClinicAsync(Guid clinicId) => Task.FromResult(clinicId);
        public Task<bool> ClinicExistsAsync(Guid clinicId) =>
            Task.FromResult(ExistingClinic?.Id == clinicId);
        public Task<(IReadOnlyList<Clinic> Items, int TotalCount)> SearchClinicsAsync(
            ClinicManagement.Application.Models.PageQuery query,
            int offset) => throw new NotSupportedException();
    }
}
