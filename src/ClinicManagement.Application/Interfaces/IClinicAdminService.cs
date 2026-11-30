namespace ClinicManagement.Application.Interfaces;

/// <summary>Assigns clinic administrators.</summary>
public interface IClinicAdminService
{
    Task<Guid> AddClinicAdminAsync(Guid clinicId, string identitySubject);
}
