
namespace HealthcareManagement.Api.Integrations;

// STEP 42Q.4 — Represent an upstream AI failure.
//
// This exception identifies failures caused by
// Ollama returning an unsuccessful HTTP response
// or an unusable AI result.
//
// The API endpoint can catch this exception and
// translate it into HTTP 502.
//
// The public API response should not expose
// Ollama's raw internal error details.
public sealed class AiUpstreamException : Exception
{
    public AiUpstreamException(string message)
        : base(message)
    {
    }
}
