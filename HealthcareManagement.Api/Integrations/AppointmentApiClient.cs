using System.Net.Http;

namespace HealthcareManagement.Api.Integrations;

// STAGE 9.6 — Outbound HTTP integration
//
// This class represents a client that communicates
// with an external appointment API.
//
// Its first responsibility is deliberately simple:
// send an HTTP GET request and return the response.
//
// Later in Stage 9.6, we will extend the integration
// with resilience features such as retries and timeouts.
public class AppointmentApiClient
{
    // HttpClient is responsible for sending HTTP requests
    // and receiving HTTP responses.
    //
    // The readonly field ensures that this reference
    // cannot be reassigned after construction.
    private readonly HttpClient _httpClient;

    // Constructor injection:
    //
    // Rather than creating HttpClient using "new",
    // the client receives it through its constructor.
    //
    // Later, dependency injection and IHttpClientFactory
    // will provide this HttpClient automatically.
    public AppointmentApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    // Sends an HTTP GET request to an external endpoint.
    //
    // CancellationToken allows the caller to request
    // cancellation of the HTTP operation.
    //
    // Task<HttpResponseMessage> represents an asynchronous
    // operation that eventually produces an HTTP response.
    public async Task<HttpResponseMessage> GetAppointmentsAsync(
        CancellationToken cancellationToken = default)
    {
        // Send the GET request.
        //
        // The relative path assumes that HttpClient.BaseAddress
        // will be configured later.
        //
        // This operation may throw an exception if the request
        // fails before an HTTP response can be obtained.
        HttpResponseMessage response =
            await _httpClient.GetAsync(
                "appointments",
                cancellationToken);

        // Return the response to the caller.
        //
        // At this stage, the caller is responsible for
        // examining the HTTP status and disposing the response.
        return response;
    }
}