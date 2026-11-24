using System.Text.Json;
using HealthcareManagement.Api.Configuration;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Logging;

namespace HealthcareManagement.Api.Integrations;

// STEP 42G — Shared AI application service.
//
// This class will coordinate AI requests from
// different HealthcareManagement API endpoints.
//
// It will reuse OllamaClient for HTTP communication
// rather than implementing HTTP requests itself.
public sealed class AiService
{
    // Store the OllamaClient supplied by dependency injection.
    private readonly OllamaClient _ollamaClient;

    // STEP 42T.7B — Store the bound Ollama configuration.
    private readonly OllamaOptions _ollamaOptions;

    // STEP 42T.8D — Store the structured logging dependency.
    private readonly ILogger<AiService> _logger;

    // Constructor:
    // Receives an OllamaClient and stores it
    // for use by this service's methods.
    public AiService(OllamaClient ollamaClient, IOptions<OllamaOptions> ollamaOptions, ILogger<AiService> logger)
    {
        // Store the HTTP communication dependency.
        _ollamaClient = ollamaClient;

        // Retrieve the actual configuration object (.Value) from the IOptions wrapper and store its reference.
        _ollamaOptions = ollamaOptions.Value;

        // Store the logger supplied by dependency injection.
        _logger = logger;
    }


    // STEP 42Q.2 — Return a structured AI result.
    //
    // The completed Task now provides an AiAnswerResult
    // containing Model, Answer and Done.
    public async Task<AiAnswerResult> AskAsync(
        string question,
        CancellationToken cancellationToken)
    {
        // Construct the C# request object that will
        // eventually be serialized into JSON for Ollama.
        var ollamaRequest = new OllamaGenerateRequest
        {
            // STEP 42T.7C — Retrieve the model from configuration
            // rather than using a hardcoded model name.
            Model = _ollamaOptions.Model,
            Prompt = question,
            Stream = false,
            Think = false
        };


        // STEP 42Q.6 — Handle HTTP communication failures.
        //
        // Declare the response variable before the try block.
        // It will receive the HttpResponseMessage if the
        // HTTP operation completes successfully.
        HttpResponseMessage response;

        try
        {
            // Attempt HTTP communication with Ollama.
            //
            // GenerateAsync returns a Task<HttpResponseMessage>.
            // await retrieves the HttpResponseMessage when
            // that task completes successfully.
            response = await _ollamaClient.GenerateAsync(
                ollamaRequest,
                cancellationToken);
        }
        // STEP 42T.8G — Handle HTTP communication failures.
        catch (HttpRequestException ex)
        {
            // Record structured diagnostic information.
            // HttpRequestError identifies the type of communication failure
            // without exposing the raw exception message.
            _logger.LogError(
                "Unable to communicate with Ollama model {ModelName}. " +
                "HTTP request error: {RequestError}.",
                _ollamaOptions.Model,
                ex.HttpRequestError);

            // Propagate the failure to the calling endpoint.
            throw new AiUpstreamException(
                "Unable to communicate with Ollama.");
        }


        // STEP 42T.8H — Handle upstream timeouts and cancellation.
        catch (OperationCanceledException)
            when (!cancellationToken.IsCancellationRequested)
        {
            // Record structured diagnostic information.
            // Do not record caller-requested cancellation
            // as an upstream service failure.
            _logger.LogError(
                "Ollama request for model {ModelName} timed out " +
                "or was cancelled upstream.",
                _ollamaOptions.Model);

            // Propagate the upstream failure to the calling endpoint.
            throw new AiUpstreamException(
                "Ollama HTTP request timed out or was cancelled upstream.");
        }


         // Ensure the HTTP response is disposed when
        // AskAsync exits, including when a later
        // validation step throws an exception.
        using var responseToDispose = response;


        // STEP 42T.8F — Handle unsuccessful upstream HTTP responses.
        if (!response.IsSuccessStatusCode)
        {
            // Record structured diagnostic information.
            // Do not log the raw upstream response body
            // because it could contain sensitive information.
            _logger.LogError(
                "Ollama model {ModelName} returned HTTP {StatusCode}.",
                _ollamaOptions.Model,
                (int)response.StatusCode);

            // Propagate the failure to the calling endpoint.
            throw new AiUpstreamException(
                $"Ollama returned HTTP {(int)response.StatusCode}.");
        }

        // STEP 42M — Read Ollama's successful HTTP response.
        //
        // At this point, the HTTP status check has passed.
        //
        // response.Content represents the HTTP response body.
        // ReadAsStringAsync() reads that content as a string.

        string responseBody =
            await response.Content.ReadAsStringAsync(
                cancellationToken);




        // STEP 42Q.7 — Handle malformed JSON from Ollama.
        //
        // SOURCE:
        // responseBody contains the HTTP response body.
        //
        // OPERATION:
        // Attempt to deserialize the JSON into our
        // OllamaGenerateResponse C# object.
        //
        // FAILURE:
        // If the JSON is malformed or incompatible,
        // JsonSerializer may throw JsonException.
        //
        // DESTINATION:
        // Convert that failure into AiUpstreamException
        // so the API endpoint can eventually return HTTP 502.

        OllamaGenerateResponse? ollamaResponse;

        try
        {
            ollamaResponse =
                JsonSerializer.Deserialize<OllamaGenerateResponse>(
                    responseBody);
        }
        // STEP 42T.8I — Handle malformed upstream JSON.
        catch (JsonException ex)
        {
            // Record structured diagnostic information about
            // where the JSON deserialization failure occurred.
            // Do not log the raw JSON or exception message
            // because they could contain sensitive information.
            _logger.LogError(
                "Ollama model {ModelName} returned invalid JSON. " +
                "Line: {LineNumber}, byte position: {BytePosition}.",
                _ollamaOptions.Model,
                ex.LineNumber,
                ex.BytePositionInLine);

            // Propagate the failure to the calling endpoint.
            throw new AiUpstreamException(
                "Ollama returned invalid JSON.");
        }


       // STEP 42T.8J — Handle a null upstream JSON response.
        if (ollamaResponse is null)
        {
            // Record structured diagnostic information.
            // The JSON is syntactically valid, but the
            // required response object is missing.
            _logger.LogError(
                "Ollama model {ModelName} returned a null JSON response.",
                _ollamaOptions.Model);

            // Propagate the failure to the calling endpoint.
            throw new AiUpstreamException(
                "Ollama returned a null JSON response.");
        }


        // STEP 42O — Extract Ollama's generated answer.
        //
        // SOURCE:
        // ollamaResponse is the deserialized C# object.
        //
        // DESTINATION:
        // answer is a string containing the generated text.

        string answer = ollamaResponse.Response ?? string.Empty;

        // Ollama may include reasoning text followed by
        // a closing </think> marker.
        //
        // Find the LAST occurrence of that marker.
        int thinkEndIndex = answer.LastIndexOf(
            "</think>",
            StringComparison.Ordinal);

        // If the marker exists, remove everything
        // up to and including it.
        if (thinkEndIndex >= 0)
        {
            answer = answer.Substring(
                thinkEndIndex + "</think>".Length);
        }

        // Remove leading and trailing whitespace.
        answer = answer.Trim();

        // STEP 42T.8K — Validate the extracted AI answer.
        if (string.IsNullOrWhiteSpace(answer))
        {
            // Record structured diagnostic information.
            // Do not log the answer itself because it
            // could contain sensitive healthcare information.
            _logger.LogError(
                "Ollama model {ModelName} returned an empty answer.",
                _ollamaOptions.Model);

            // Propagate the failure to the calling endpoint.
            throw new AiUpstreamException(
                "Ollama returned an empty answer.");
        }

        // STEP 42Q.2 — Construct the structured result.
        //
        // SOURCE:
        // ollamaResponse.Model — model identifier.
        // answer               — cleaned generated text.
        // ollamaResponse.Done  — generation completion flag.
        //
        // DESTINATION:
        // AiAnswerResult returned to the calling endpoint.
        return new AiAnswerResult(
            ollamaResponse.Model,
            answer,
            ollamaResponse.Done
        );

    }
}
