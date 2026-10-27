using System.ComponentModel.DataAnnotations;

namespace HealthcareManagement.Api;

public class RegisterPatientRequest
{
    [Required]
    [StringLength(10, MinimumLength = 10)]
    [RegularExpression(@"^\d{10}$")]
    public string NHSNumber { get; set; } = "";
    [Required]
    public string FirstName { get; set; } = "";
    [Required]
    public string LastName { get; set; } = "";
}
