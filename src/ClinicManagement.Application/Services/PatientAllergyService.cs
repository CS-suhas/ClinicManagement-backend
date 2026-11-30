using ClinicManagement.Application.Authorization;
using ClinicManagement.Application.Common;
using ClinicManagement.Application.Common.Exceptions;
using ClinicManagement.Application.Interfaces;
using ClinicManagement.Application.Mapping;
using ClinicManagement.Application.Models;
using ClinicManagement.Application.Repositories;
using ClinicManagement.Domain.Exceptions;

namespace ClinicManagement.Application.Services;

public class PatientAllergyService(
    IPatientReader patientReader,
    IPatientAllergyRepository patientAllergyRepository,
    IAllergyTypeRepository allergyTypeRepository,
    IPatientAccessPolicy accessPolicy) : IPatientAllergyService
{
    public async Task<IEnumerable<PatientAllergyResponse>> GetPatientAllergiesAsync(Guid patientId)
    {
        RequestValidator.EnsureGuid(patientId, nameof(patientId), "Patient ID");
        await accessPolicy.EnsureCanReadAsync(patientId);

        await patientReader.GetRequiredPatientAsync(patientId);

        var allergies = await patientAllergyRepository.GetAllergiesByPatientIdAsync(patientId);
        return allergies.Select(allergy => allergy.ToResponse());
    }

    public async Task<PagedResponse<PatientAllergyResponse>> SearchPatientAllergiesAsync(
        Guid patientId,
        PageQuery query)
    {
        RequestValidator.EnsureGuid(patientId, nameof(patientId), "Patient ID");
        await accessPolicy.EnsureCanReadAsync(patientId);
        await patientReader.GetRequiredPatientAsync(patientId);

        var offset = query.GetOffset();
        var (items, totalCount) = await patientAllergyRepository.SearchPatientAllergiesAsync(patientId, query, offset);
        return new PagedResponse<PatientAllergyResponse>(
            items.Select(item => item.ToResponse()).ToArray(),
            totalCount,
            query.Page,
            query.PageSize);
    }

    public async Task<PagedResponse<AllergyTypeResponse>> GetSelectableAllergyTypesAsync(
        Guid patientId,
        Guid? selectedAllergyId,
        PageQuery query)
    {
        RequestValidator.EnsureGuid(patientId, nameof(patientId), "Patient ID");
        await accessPolicy.EnsureCanReadAsync(patientId);
        await patientReader.GetRequiredPatientAsync(patientId);
        if (selectedAllergyId.HasValue)
            RequestValidator.EnsureGuid(selectedAllergyId.Value, nameof(selectedAllergyId), "Allergy type ID");

        var offset = query.GetOffset();
        var (items, totalCount) = await patientAllergyRepository.GetSelectableAllergyTypesAsync(
            patientId,
            selectedAllergyId,
            query,
            offset);
        var counts = await allergyTypeRepository.GetPatientCountsByAllergyTypeAsync();
        return new PagedResponse<AllergyTypeResponse>(
            items.Select(item => item.ToResponse(counts.GetValueOrDefault(item.Id))).ToArray(),
            totalCount,
            query.Page,
            query.PageSize);
    }

    public async Task<Guid> UpsertPatientAllergyAsync(Guid patientId, PatientAllergyRequest request)
    {
        RequestValidator.EnsureGuid(patientId, nameof(patientId), "Patient ID");
        RequestValidator.EnsureGuid(request.AllergyId, nameof(request.AllergyId), "Allergy type ID");
        await accessPolicy.EnsureCanEditAsync(patientId);

        await patientReader.GetRequiredPatientAsync(patientId);
        _ = await allergyTypeRepository.GetAllergyTypeByIdAsync(request.AllergyId)
            ?? throw new ResourceNotFoundException("Allergy type", request.AllergyId);

        var severity = request.Severity;
        if (!Enum.IsDefined(severity))
        {
            throw new DomainValidationException("Allergy severity is invalid.", nameof(request.Severity));
        }

        return await patientAllergyRepository.UpsertPatientAllergyAsync(
            patientId,
            request.AllergyId,
            severity,
            request.Notes);
    }

    public async Task<Guid> DeletePatientAllergyAsync(Guid patientId, Guid allergyId)
    {
        RequestValidator.EnsureGuid(patientId, nameof(patientId), "Patient ID");
        RequestValidator.EnsureGuid(allergyId, nameof(allergyId), "Allergy type ID");
        await accessPolicy.EnsureCanEditAsync(patientId);

        await patientReader.GetRequiredPatientAsync(patientId);
        if (await patientAllergyRepository.DeletePatientAllergyAsync(patientId, allergyId) == Guid.Empty)
            throw new ResourceNotFoundException("Patient allergy", allergyId);
        return allergyId;
    }
}
