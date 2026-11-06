

namespace HealthcareManagement.Api;

// Converts Patient domain entities into public API response DTOs.
// This keeps response mapping consistent across API endpoints.
public static class PatientMapper
{
    // Convert a Patient domain entity into a PatientResponse DTO.
    public static PatientResponse ToResponse(Patient patient)
    {
        return new PatientResponse
        {
            NHSNumber = patient.NHSNumber,
            FirstName = patient.FirstName,
            LastName = patient.LastName
        };
    }
}
