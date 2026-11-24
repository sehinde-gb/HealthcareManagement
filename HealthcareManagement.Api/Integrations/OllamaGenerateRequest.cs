
using System.Text.Json.Serialization;

namespace HealthcareManagement.Api.Integrations;

// STAGE 12.2 — Ollama inference request
//
// Represents the JSON body sent to Ollama's
// POST /api/generate endpoint.
//
// JsonPropertyName maps C# property names to the
// exact JSON property names expected by Ollama.
public class OllamaGenerateRequest
{
    // Identifies the AI model to invoke.
    //
    // Example: qwen3:4b
    [JsonPropertyName("model")]
    public string Model { get; set; } = string.Empty;

    // The instruction or question sent to the model.
    [JsonPropertyName("prompt")]
    public string Prompt { get; set; } = string.Empty;

    // false means Ollama should return one complete
    // response instead of streaming response chunks.
    [JsonPropertyName("stream")]
    public bool Stream { get; set; } = false;

    // Requests that the model does not produce
    // a separate thinking response.
    //
    // Model behaviour still needs verification.
    [JsonPropertyName("think")]
    public bool Think { get; set; } = false;
}
