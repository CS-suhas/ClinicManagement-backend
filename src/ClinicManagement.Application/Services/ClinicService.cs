using ClinicManagement.Application.Authorization;
using ClinicManagement.Application.Interfaces;
using ClinicManagement.Application.Repositories;
using ClinicManagement.Application.Common;
using ClinicManagement.Application.Mapping;
using ClinicManagement.Application.Models;
using ClinicManagement.Domain.Enums;

namespace ClinicManagement.Application.Services;

public class ClinicService(
    IClinicRepository clinicRepository,
    IProviderRepository providerRepository,
    IAppointmentRepository appointmentRepository,
    IClinicAccessPolicy accessPolicy) : IClinicService
{
    public async Task<ClinicResponse> GetClinicByIdAsync(Guid clinicId)
    {
        RequestValidator.EnsureGuid(clinicId, nameof(clinicId), "Clinic ID");

        var clinic = await clinicRepository.GetRequiredClinicAsync(clinicId);
        return clinic.ToResponse();
    }

    public async Task<IEnumerable<ClinicListItemResponse>> GetAllClinicsAsync()
    {
        var clinics = await clinicRepository.GetAllClinicsAsync();
        var providerCounts = await providerRepository.GetVerifiedProviderCountsByClinicAsync();
        return clinics.Select(clinic => clinic.ToListItem(providerCounts.GetValueOrDefault(clinic.Id))).ToList();
    }

    public async Task<PagedResponse<ClinicListItemResponse>> SearchClinicsAsync(PageQuery query)
    {
        var offset = query.GetOffset();
        var (items, totalCount) = await clinicRepository.SearchClinicsAsync(query, offset);
        var providerCounts = await providerRepository.GetVerifiedProviderCountsByClinicAsync();
        return new PagedResponse<ClinicListItemResponse>(
            items.Select(item => item.ToListItem(providerCounts.GetValueOrDefault(item.Id))).ToArray(),
            totalCount,
            query.Page,
            query.PageSize);
    }

    public async Task<List<ProviderResponse>> GetProvidersByClinicIdAsync(Guid clinicId)
    {
        RequestValidator.EnsureGuid(clinicId, nameof(clinicId), "Clinic ID");

        await clinicRepository.GetRequiredClinicAsync(clinicId);

        var providers = await providerRepository.GetProvidersByClinicIdAsync(clinicId);
        var seesApplicants = await accessPolicy.CanSeeUnverifiedProvidersAsync(clinicId);
        return providers
            .Where(provider => seesApplicants || provider.VerificationStatus == ProviderVerificationStatus.VERIFIED)
            .Select(provider => provider.ToResponse())
            .ToList();
    }

    public async Task<List<AppointmentResponse>> GetAppointmentsByClinicIdAsync(Guid clinicId)
    {
        RequestValidator.EnsureGuid(clinicId, nameof(clinicId), "Clinic ID");
        await accessPolicy.EnsureCanReadAppointmentsAsync(clinicId);

        await clinicRepository.GetRequiredClinicAsync(clinicId);

        var appointments = await appointmentRepository.GetAppointmentsByClinicIdAsync(clinicId);
        return appointments.Select(appointment => appointment.ToResponse()).ToList();
    }

    public async Task<Guid> AddClinicAsync(ClinicRequest request)
    {
        ValidateRequest(request);

        var clinic = request.ToEntity();
        await clinicRepository.AddClinicAsync(clinic);
        return clinic.Id;
    }

    public async Task<Guid> UpdateClinicAsync(ClinicRequest request)
    {
        ValidateRequest(request);

        var clinic = await clinicRepository.GetRequiredClinicAsync(request.Id);
        request.ApplyTo(clinic);
        await clinicRepository.UpdateClinicAsync(clinic);
        return clinic.Id;
    }

    public async Task<Guid> DeleteClinicAsync(Guid clinicId)
    {
        RequestValidator.EnsureGuid(clinicId, nameof(clinicId), "Clinic ID");

        var clinic = await clinicRepository.GetRequiredClinicAsync(clinicId);
        await clinicRepository.DeleteClinicAsync(clinic.Id);
        return clinicId;
    }

    private static void ValidateRequest(ClinicRequest request)
    {
        RequestValidator.EnsureGuid(request.Id, "id", "Clinic ID");
        RequestValidator.EnsureText(request.Name, "name", "Clinic name");
    }
}
