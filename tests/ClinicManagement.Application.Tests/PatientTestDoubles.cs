using ClinicManagement.Application.Models;
using ClinicManagement.Application.Repositories;
using ClinicManagement.Domain.Entities;
using ClinicManagement.Domain.Enums;

namespace ClinicManagement.Application.Tests;

/// <summary>Hand-written fakes and builders shared by the patient service tests.</summary>
internal static class PatientTestDoubles
{
    internal static TestCurrentUser SignedInPatient(Guid patientId) =>
        new()
        {
            Patient = Patient.Create(patientId, "Ada", "Lovelace", new DateOnly(1985, 12, 10), "ada@example.com", "555-0100")
        };

    internal static readonly TestCurrentUser Admin = new() { Roles = ["admin"] };

    internal sealed class FakePatientRepository : IPatientReader, IPatientWriter
    {
        public Task<IReadOnlyDictionary<Guid, PatientAllergySummary>> GetAllergySummariesAsync(
            IReadOnlyCollection<Guid>? patientIds) => throw new NotSupportedException();

        public Task<Patient?> GetByUserIdAsync(Guid userId) => Task.FromResult<Patient?>(null);
        public Patient? AddedPatient { get; private set; }
        public Patient? UpdatedPatient { get; private set; }
        public Patient? ExistingPatient { get; init; }
        public bool HasDependentRecords { get; init; }
        public Guid? DeletedPatientId { get; private set; }
        public int PatientLookupCount { get; private set; }

        public Task<Patient?> GetPatientByIdAsync(Guid patientId)
        {
            PatientLookupCount++;
            return Task.FromResult(ExistingPatient?.Id == patientId ? ExistingPatient : null);
        }
        public Task<IEnumerable<Patient>> GetAllPatientsAsync() =>
            Task.FromResult<IEnumerable<Patient>>(Array.Empty<Patient>());
        public Task<Guid> AddPatientAsync(Patient patient)
        {
            AddedPatient = patient;
            return Task.FromResult(patient.Id);
        }
        public Task<Guid> UpdatePatientAsync(Patient patient)
        {
            UpdatedPatient = patient;
            return Task.FromResult(patient.Id);
        }
        public Task<Guid> DeletePatientAsync(Guid patientId)
        {
            DeletedPatientId = patientId;
            return Task.FromResult(patientId);
        }
        public Task<bool> PatientExistsAsync(Guid patientId) => Task.FromResult(false);
        public Task<bool> HasDependentRecordsAsync(Guid patientId) => Task.FromResult(HasDependentRecords);
        public Task<(IReadOnlyList<Patient> Items, int TotalCount)> SearchPatientsAsync(PageQuery query, int offset) =>
            throw new NotSupportedException();
    }

    internal sealed class FakePatientAllergyRepository : IPatientAllergyRepository
    {
        public List<PatientAllergy> PatientAllergies { get; } = [];

        public Task<IEnumerable<PatientAllergy>> GetAllergiesByPatientIdAsync(Guid patientId) =>
            Task.FromResult<IEnumerable<PatientAllergy>>(PatientAllergies);
        public Task<(IReadOnlyList<PatientAllergy> Items, int TotalCount)> SearchPatientAllergiesAsync(
            Guid patientId,
            PageQuery query,
            int offset) => throw new NotSupportedException();
        public Task<(IReadOnlyList<AllergyType> Items, int TotalCount)> GetSelectableAllergyTypesAsync(
            Guid patientId,
            Guid? selectedAllergyId,
            PageQuery query,
            int offset) =>
            throw new NotSupportedException();
        public Task<Guid> UpsertPatientAllergyAsync(
            Guid patientId,
            Guid allergyId,
            AllergySeverity severity,
            string? notes) => throw new NotSupportedException();
        public Task<Guid> DeletePatientAllergyAsync(Guid patientId, Guid allergyId) =>
            throw new NotSupportedException();
    }

    internal sealed class FakeAppointmentRepository : IAppointmentRepository
    {
        public Task<IReadOnlyList<DateTimeOffset>> GetActiveStartTimesInRangeAsync(
            Guid providerId,
            DateTimeOffset start,
            DateTimeOffset end) => throw new NotSupportedException();

        public Task<bool> TryUpdateStatusAsync(
            Guid appointmentId,
            ClinicManagement.Domain.Enums.AppointmentStatus expected,
            ClinicManagement.Domain.Enums.AppointmentStatus next) => throw new NotSupportedException();
        public Task<IReadOnlyList<ClinicManagement.Application.Models.AppointmentListResponse>>
            GetProviderAppointmentsInRangeAsync(
                Guid providerId,
                DateTimeOffset start,
                DateTimeOffset end,
                bool includeInactive) => throw new NotSupportedException();
        public List<Appointment> Appointments { get; } = [];

        public Task<Appointment?> GetAppointmentByIdAsync(Guid appointmentId) =>
            Task.FromResult<Appointment?>(null);
        public Task<IEnumerable<Appointment>> GetAllAppointmentsAsync() =>
            Task.FromResult<IEnumerable<Appointment>>(Appointments);
        public Task<Guid> AddAppointmentAsync(Appointment appointment, Guid patientId, Guid providerId) =>
            Task.FromResult(appointment.Id);
        public Task<Guid> UpdateAppointmentAsync(Appointment appointment, Guid patientId, Guid providerId) =>
            Task.FromResult(appointment.Id);
        public Task<Guid> DeleteAppointmentAsync(Guid appointmentId) => Task.FromResult(appointmentId);
        public Task<IEnumerable<Appointment>> GetAppointmentsByProviderIdAsync(Guid providerId) =>
            Task.FromResult<IEnumerable<Appointment>>(Appointments.Where(a => a.ProviderId == providerId));
        public Task<IEnumerable<Appointment>> GetAppointmentsByPatientIdAsync(Guid patientId) =>
            Task.FromResult<IEnumerable<Appointment>>(Appointments.Where(a => a.PatientId == patientId));
        public Task<IEnumerable<Appointment>> GetAppointmentsByClinicIdAsync(Guid clinicId) =>
            Task.FromResult<IEnumerable<Appointment>>(Appointments.Where(a => a.Provider.ClinicId == clinicId));
        public Task<(IReadOnlyList<AppointmentListResponse> Items, int TotalCount)> SearchAppointmentsAsync(
            AppointmentSearchQuery query,
            int offset) => throw new NotSupportedException();
        public Task<IReadOnlyList<AppointmentListResponse>> GetUpcomingAppointmentsAsync(
            DateTimeOffset from,
            int count) => throw new NotSupportedException();
        public Task<bool> HasProviderAppointmentOverlapAsync(
            Guid providerId,
            DateTimeOffset appointmentStart,
            DateTimeOffset appointmentEnd,
            Guid? excludedAppointmentId) => throw new NotSupportedException();
    }

    internal sealed class FakeAllergyTypeRepository : IAllergyTypeRepository
    {
        public Task<IReadOnlyDictionary<Guid, int>> GetPatientCountsByAllergyTypeAsync() =>
            throw new NotSupportedException();

        public Task<AllergyType?> GetAllergyTypeByIdAsync(Guid allergyTypeId) => Task.FromResult<AllergyType?>(null);
        public Task<IEnumerable<AllergyType>> GetAllAllergyTypesAsync() =>
            Task.FromResult<IEnumerable<AllergyType>>(Array.Empty<AllergyType>());
        public Task<IEnumerable<Patient>> GetPatientsByAllergyTypeIdAsync(Guid allergyTypeId) =>
            Task.FromResult<IEnumerable<Patient>>(Array.Empty<Patient>());
        public Task<bool> HasPatientsWithAllergyTypeAsync(Guid allergyTypeId) => Task.FromResult(false);
        public Task<Guid> AddAllergyTypeAsync(AllergyType request) => Task.FromResult(request.Id);
        public Task<Guid> UpdateAllergyTypeAsync(AllergyType request) => Task.FromResult(request.Id);
        public Task<Guid> DeleteAllergyTypeAsync(Guid allergyTypeId) => Task.FromResult(allergyTypeId);
        public Task<(IReadOnlyList<AllergyType> Items, int TotalCount)> SearchAllergyTypesAsync(
            PageQuery query,
            int offset) => throw new NotSupportedException();
    }
}
