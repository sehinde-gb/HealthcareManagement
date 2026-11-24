namespace HealthcareManagement.Api.Integrations;

// Represents the JSON request received by our
// HealthcareManagement API from an external caller.
public sealed class AiAskRequest
{
    // Stores the question supplied by the API caller.
    //
    // ASP.NET Core populates this property when it
    // deserializes the incoming JSON request body.
    public string Question { get; set; } = string.Empty;
}