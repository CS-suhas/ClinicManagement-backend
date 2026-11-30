using ClinicManagement.Application.Authorization;
using ClinicManagement.Application.Interfaces;
using ClinicManagement.Application.Repositories;
using ClinicManagement.Application.Common;
using ClinicManagement.Application.Mapping;
using ClinicManagement.Application.Models;
using ClinicManagement.Domain.Exceptions;

namespace ClinicManagement.Application.Services;

public class PatientService(
    IPatientRepository patientRepository,
    IAppointmentRepository appointmentRepository,
    IPatientAccessPolicy accessPolicy) : IPatientService
{
    public async Task<PatientResponse> GetPatientByIdAsync(Guid patientId)
    {
        RequestValidator.EnsureGuid(patientId, nameof(patientId), "Patient ID");
        await accessPolicy.EnsureCanReadAsync(patientId);

        var patient = await patientRepository.GetRequiredPatientAsync(patientId);
        return patient.ToResponse();
    }

    public async Task<List<PatientListItemResponse>> GetAllPatientsAsync()
    {
        var patients = (await patientRepository.GetAllPatientsAsync()).ToList();
        var summaries = await patientRepository.GetAllergySummariesAsync(null);
        return patients.Select(patient => patient.ToListItem(summaries)).ToList();
    }

    public async Task<PagedResponse<PatientListItemResponse>> SearchPatientsAsync(PageQuery query)
    {
        var offset = query.GetOffset();
        var (items, totalCount) = await patientRepository.SearchPatientsAsync(query, offset);
        var summaries = await patientRepository.GetAllergySummariesAsync(items.Select(item => item.Id).ToArray());
        return new PagedResponse<PatientListItemResponse>(
            items.Select(item => item.ToListItem(summaries)).ToArray(),
            totalCount,
            query.Page,
            query.PageSize);
    }

    public async Task<List<AppointmentResponse>> GetAppointmentsByPatientIdAsync(Guid patientId)
    {
        RequestValidator.EnsureGuid(patientId, nameof(patientId), "Patient ID");
        await accessPolicy.EnsureCanReadAsync(patientId);

        await patientRepository.GetRequiredPatientAsync(patientId);

        var appointments = await appointmentRepository.GetAppointmentsByPatientIdAsync(patientId);
        return appointments.Select(appointment => appointment.ToResponse()).ToList();
    }

    public async Task<Guid> AddPatientAsync(PatientRequest patient)
    {
        ValidateRequest(patient);

        var newPatient = patient.ToEntity();

        await patientRepository.AddPatientAsync(newPatient);
        return newPatient.Id;
    }

    public async Task<Guid> UpdatePatientAsync(PatientRequest request)
    {
        ValidateRequest(request);
        await accessPolicy.EnsureCanEditAsync(request.Id);

        var patient = await patientRepository.GetRequiredPatientAsync(request.Id);

        request.ApplyTo(patient);
        await patientRepository.UpdatePatientAsync(patient);
        return patient.Id;
    }

    public async Task<Guid> DeletePatientAsync(Guid patientId)
    {
        RequestValidator.EnsureGuid(patientId, nameof(patientId), "Patient ID");

        var patient = await patientRepository.GetRequiredPatientAsync(patientId);

        if (await patientRepository.HasDependentRecordsAsync(patientId))
        {
            throw new PatientHasRecordsException(patientId);
        }

        await patientRepository.DeletePatientAsync(patient.Id);
        return patientId;
    }

    private static void ValidateRequest(PatientRequest request)
    {
        RequestValidator.EnsureGuid(request.Id, "id", "Patient ID");
        RequestValidator.EnsureText(request.FirstName, "firstName", "First name");
        RequestValidator.EnsureText(request.LastName, "lastName", "Last name");
        RequestValidator.EnsureDateOfBirth(request.DateOfBirth);
        RequestValidator.EnsureText(request.PhoneNumber, "phoneNumber", "Phone number");
        RequestValidator.EnsureEmail(request.Email);
    }
}
