
namespace HealthcareManagement.Api.Integrations;

// STEP 42Q.1 — Shared AI result.
//
// This record contains the information returned
// by our AI application service.
//
// Model:
// Identifies the Ollama model used.
//
// Answer:
// Contains the cleaned AI-generated text.
//
// Done:
// Indicates whether Ollama reports that
// generation has finished.
// It does NOT establish factual correctness.
public sealed record AiAnswerResult(
    string Model,
    string Answer,
    bool Done);
