using ClinicManagement.Application.Authorization;
using ClinicManagement.Application.Common;
using ClinicManagement.Application.Interfaces;
using ClinicManagement.Application.Models;
using ClinicManagement.Application.Repositories;
using ClinicManagement.Domain.Entities;
using ClinicManagement.Domain.Enums;

namespace ClinicManagement.Application.Services;

public class PatientSummaryService(
    IPatientReader patientReader,
    IPatientAllergyRepository patientAllergyRepository,
    IAppointmentRepository appointmentRepository,
    ICurrentUser currentUser,
    IPatientAccessPolicy accessPolicy,
    TimeProvider timeProvider) : IPatientSummaryService
{
    private const int RecentVisitCount = 3;

    public async Task<PatientSummaryResponse> GetPatientSummaryAsync(Guid patientId)
    {
        RequestValidator.EnsureGuid(patientId, nameof(patientId), "Patient ID");
        currentUser.RequireAuthenticated();

        var appointments = (await appointmentRepository.GetAppointmentsByPatientIdAsync(patientId)).ToList();
        var scope = await accessPolicy.ResolveSummaryScopeAsync(patientId, appointments);

        var patient = await patientReader.GetRequiredPatientAsync(patientId);

        var visible = appointments.Where(scope.Includes).ToList();
        var now = timeProvider.GetUtcNow();
        var active = visible
            .Where(appointment => appointment.Status is not (AppointmentStatus.DECLINED or AppointmentStatus.CANCELLED))
            .ToList();

        var lastVisit = active
            .Where(appointment => appointment.AppointmentDateTime < now)
            .OrderByDescending(appointment => appointment.AppointmentDateTime)
            .ThenBy(appointment => appointment.Id)
            .FirstOrDefault();
        var nextVisit = active
            .Where(appointment => appointment.AppointmentDateTime >= now)
            .OrderBy(appointment => appointment.AppointmentDateTime)
            .ThenBy(appointment => appointment.Id)
            .FirstOrDefault();
        var recent = visible
            .OrderByDescending(appointment => appointment.AppointmentDateTime)
            .ThenBy(appointment => appointment.Id)
            .Take(RecentVisitCount)
            .Select(ToVisitResponse)
            .ToList();

        var allergies = (await patientAllergyRepository.GetAllergiesByPatientIdAsync(patientId))
            .Select(allergy => new PatientSummaryAllergy(
                allergy.AllergyId,
                allergy.AllergyType.Name,
                allergy.Severity))
            .ToList();

        return new PatientSummaryResponse(
            new PatientSummaryPatient(
                patient.Id,
                patient.FirstName,
                patient.LastName,
                patient.DateOfBirth,
                patient.Email,
                patient.PhoneNumber),
            allergies,
            lastVisit is null ? null : ToVisitResponse(lastVisit),
            nextVisit is null ? null : ToVisitResponse(nextVisit),
            new PatientVisitCounts(
                visible.Count,
                visible.Count(appointment => appointment.Status == AppointmentStatus.REQUESTED),
                visible.Count(appointment => appointment.Status == AppointmentStatus.CONFIRMED),
                visible.Count(appointment => appointment.Status == AppointmentStatus.COMPLETED),
                visible.Count(appointment => appointment.Status == AppointmentStatus.CANCELLED),
                visible.Count(appointment => appointment.Status == AppointmentStatus.DECLINED)),
            recent);
    }

    private static PatientVisitResponse ToVisitResponse(Appointment appointment) =>
        new(
            appointment.Id,
            appointment.AppointmentDateTime,
            appointment.ReasonForVisit,
            appointment.Status,
            $"{appointment.Provider.FirstName} {appointment.Provider.LastName}");
}
