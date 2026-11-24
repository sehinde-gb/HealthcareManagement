using System.ComponentModel.DataAnnotations;

namespace HealthcareManagement.Api.Configuration;

// STAGE 12.2 — Ollama configuration
//
// Represents the configuration required to communicate
// with the Ollama HTTP API running on the Mac.
//
// This is a configuration class, not a domain entity.
//
// Values will be loaded from application configuration
// using the ASP.NET Core Options pattern.

public class OllamaOptions
{
    // The HTTP address of the Ollama server.
    //
    // Example:
    // http://172.16.204.1:11434
    //
    // [Required] ensures the configured value
    // is not null, empty or whitespace.
    //
    // [Url] checks that the value has a valid
    // URL format. It does not test connectivity.
    [Required]
    [Url]
    public string BaseUrl { get; set; } = string.Empty;

    // The name of the AI model to invoke.
    //
    // Example:
    // qwen3:4b
    //
    // The model must already be installed in Ollama.
    //
    // [Required] prevents an empty model name.
    [Required]
    public string Model { get; set; } = string.Empty;

}