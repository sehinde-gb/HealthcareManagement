
namespace HealthcareManagement.Api;

// Defines the patient information returned to an API client.
// This DTO separates the public HTTP response from the Patient domain entity.
public class PatientResponse
{

    public string NHSNumber { get; set; } = "";

    public string FirstName { get; set; } = "";

    public string LastName { get; set; } = "";

}
