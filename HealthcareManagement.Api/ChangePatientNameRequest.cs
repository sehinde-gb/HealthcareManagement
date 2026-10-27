using System.ComponentModel.DataAnnotations;

namespace HealthcareManagement.Api;

public class ChangePatientNameRequest
{

    [Required]
    public string FirstName { get; set; } = "";

    [Required]
    public string LastName { get; set; } = "";

}
