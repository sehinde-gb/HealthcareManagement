

using System.Net.Http;
using System.Net.Http.Json;

namespace HealthcareManagement.Api.Integrations;

// STAGE 12.2 — Ollama HTTP integration
//
// Communicates with the Ollama HTTP API running
// on the Mac.
//
// This class uses constructor-injected HttpClient,
// following the typed HTTP client pattern used
// in Stage 9.6.
public class OllamaClient
{
    // Stores the injected HTTP client.
    //
    // readonly prevents the field reference from
    // being reassigned after construction.
    private readonly HttpClient _httpClient;



    // Constructor dependency injection.
    //
    // ASP.NET Core will supply the HttpClient
    // when we register OllamaClient as a typed client.
    public OllamaClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    // Sends a prompt request to Ollama.
    //
    // The request object contains the model name,
    // prompt, streaming setting and thinking setting.
    //
    // Task<HttpResponseMessage> means this method
    // asynchronously produces an HTTP response.
    //
    // CancellationToken allows the caller to request
    // cancellation of the HTTP operation.
    public async Task<HttpResponseMessage> GenerateAsync(
        OllamaGenerateRequest request,
        CancellationToken cancellationToken = default)
    {
        // Serialize the C# request object into JSON
        // and send it using HTTP POST.
        //
        // "api/generate" is a relative URL.
        //
        // HttpClient.BaseAddress will be configured
        // through dependency injection in a later step.
        HttpResponseMessage response =
            await _httpClient.PostAsJsonAsync(
                "api/generate",
                request,
                cancellationToken);

        // Return the HTTP response to the caller.
        //
        // The caller will be responsible for checking
        // the status code, reading the response body
        // and disposing of the response.
        return response;
    }
}
