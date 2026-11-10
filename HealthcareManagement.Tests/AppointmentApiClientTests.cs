
using System.Net;
using HealthcareManagement.Api.Integrations;
// Required to configure services for the test application.
using Microsoft.AspNetCore.TestHost;

// Required for configuring HttpClient registrations.
using Microsoft.Extensions.DependencyInjection;

// Required to identify Polly's specific timeout exception.
using Polly.Timeout;
using Microsoft.Extensions.Http.Resilience;


namespace HealthcareManagement.Tests;

// STAGE 9.6 — HTTP client testing
//
// These tests verify the behaviour of AppointmentApiClient
// without making real network requests.
public class AppointmentApiClientTests
{
    [Fact]
    public async Task GetAppointmentsAsync_SendsGetRequest_ReturnsOk()
    {
        // ARRANGE
        //
        // Create a fake HTTP handler that returns 200 OK.
        //
        // The handler also checks the request method and URL.
        using var handler = new FakeHttpMessageHandler();

        // Create an HttpClient using our fake handler.
        //
        // BaseAddress allows the relative "appointments"
        // path in AppointmentApiClient to become a full URL.
        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://example.test/")
        };

        // Inject our HttpClient into AppointmentApiClient.
        var appointmentClient = new AppointmentApiClient(httpClient);

        // ACT
        //
        // Execute the method we want to test.
        using HttpResponseMessage response =
            await appointmentClient.GetAppointmentsAsync();

        // ASSERT
        //
        // Verify that the HTTP response is 200 OK.
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        // Verify that our fake handler received a request.
        Assert.True(handler.RequestReceived);

        // Verify the HTTP method and requested URL.
        Assert.Equal(HttpMethod.Get, handler.ReceivedMethod);

        Assert.Equal(
            "https://example.test/appointments",
            handler.ReceivedUri?.ToString());
    }

    // A small test-specific HTTP handler.
    //
    // HttpClient normally delegates requests to an HTTP
    // message handler that communicates over the network.
    //
    // Here, we replace that handler with our own implementation.
    //
    // This gives us complete control over the response.

    
    [Fact]
    public async Task GetAppointmentsAsync_ServerUnavailable_Returns503()
    {
        // ARRANGE
        //
        // Configure our fake handler to simulate an external
        // appointment service returning HTTP 503.
        using var handler = new FakeHttpMessageHandler(
            HttpStatusCode.ServiceUnavailable);

        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://example.test/")
        };

        var appointmentClient = new AppointmentApiClient(httpClient);

        // ACT
        //
        // The method should return the HTTP response,
        // rather than automatically throwing an exception.
        using HttpResponseMessage response =
            await appointmentClient.GetAppointmentsAsync();

        // ASSERT
        //
        // Confirm that the response contains HTTP 503.
        Assert.Equal(
            HttpStatusCode.ServiceUnavailable,
            response.StatusCode);

        // Confirm that exactly one HTTP request was made.
        //
        // No retry policy has been configured yet.
        Assert.Equal(1, handler.RequestCount);
    }


        [Fact]
    public async Task GetAppointmentsAsync_ServiceUnavailableThenOk_RetriesSuccessfully()
    {
        // ARRANGE
        //
        // Simulate an external appointment service that:
        // 1. Initially returns HTTP 503.
        // 2. Recovers and returns HTTP 200.

        var responseSequence = new Queue<HttpStatusCode>();

        responseSequence.Enqueue(HttpStatusCode.ServiceUnavailable);
        responseSequence.Enqueue(HttpStatusCode.OK);

        // Create our fake HTTP transport.
        //
        // We will use this same handler to count
        // how many requests the retry policy sends.
        using var handler = new FakeHttpMessageHandler(responseSequence);

        // Create an isolated test application.
        //
        // WithWebHostBuilder allows us to customize this
        // particular test without modifying TestApiFactory.
        using var baseFactory = new TestApiFactory();

        using var factory = baseFactory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureTestServices(services =>
            {
                // Configure the existing typed HTTP client.
                //
                // This supplies our fake handler as the
                // underlying HTTP transport while preserving
                // the resilience handler registered in Program.cs.
                services
                    .AddHttpClient<AppointmentApiClient>(client =>
                    {
                        // The application sends the relative
                        // URL "appointments", so provide a
                        // test-only base address.
                        client.BaseAddress =
                            new Uri("https://example.test/");
                    })
                    .ConfigurePrimaryHttpMessageHandler(() => handler);
            });
        });

        // Obtain the typed client from the application's
        // dependency-injection container.
        //
        // This ensures we exercise the configured
        // HTTP resilience pipeline.
        var appointmentClient =
            factory.Services.GetRequiredService<AppointmentApiClient>();

        // ACT
        //
        // Send the original HTTP request.
        //
        // The resilience handler should retry after HTTP 503.
        using HttpResponseMessage response =
            await appointmentClient.GetAppointmentsAsync();

        // ASSERT
        //
        // The final response should be HTTP 200.
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        // Exactly two requests should reach our fake handler:
        // the original request and one retry.
        Assert.Equal(2, handler.RequestCount);
    }


        [Fact]
    public async Task GetAppointmentsAsync_Persistent503_StopsAfterThreeRetries()
    {
        // ARRANGE
        //
        // Simulate an external service that remains unavailable
        // for the original request and all three retries.
        //
        // Four HTTP 503 responses are required because
        // our retry policy permits three additional attempts.
        var responseSequence = new Queue<HttpStatusCode>();

        responseSequence.Enqueue(HttpStatusCode.ServiceUnavailable);
        responseSequence.Enqueue(HttpStatusCode.ServiceUnavailable);
        responseSequence.Enqueue(HttpStatusCode.ServiceUnavailable);
        responseSequence.Enqueue(HttpStatusCode.ServiceUnavailable);

        // Create the fake handler with our response sequence.
        using var handler = new FakeHttpMessageHandler(responseSequence);

        // Start an isolated test application.
        using var baseFactory = new TestApiFactory();

        using var factory = baseFactory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureTestServices(services =>
            {
                // Reuse the application's typed HTTP client
                // and its configured resilience pipeline.
                //
                // Replace only the underlying network transport
                // with our fake HTTP handler.
                services
                    .AddHttpClient<AppointmentApiClient>(client =>
                    {
                        client.BaseAddress =
                            new Uri("https://example.test/");
                    })
                    .ConfigurePrimaryHttpMessageHandler(() => handler);
            });
        });

        // Resolve the typed client through dependency injection.
        var appointmentClient =
            factory.Services.GetRequiredService<AppointmentApiClient>();

        // ACT
        //
        // Send the request.
        //
        // The retry policy should make three additional
        // attempts because every response is HTTP 503.
        using HttpResponseMessage response =
            await appointmentClient.GetAppointmentsAsync();

        // ASSERT
        //
        // The external service never recovered.
        // The final response should therefore remain HTTP 503.
        Assert.Equal(
            HttpStatusCode.ServiceUnavailable,
            response.StatusCode);

        // One original request + three retries = four requests.
        //
        // This verifies that the retry limit is respected.
        Assert.Equal(4, handler.RequestCount);

        
    }


        [Fact]
    public async Task GetAppointmentsAsync_SlowResponse_TriggersAttemptTimeout()
    {
        // ARRANGE
        //
        // Simulate an external service that takes five seconds
        // to respond to every HTTP request.
        using var handler = new SlowHttpMessageHandler(
            TimeSpan.FromSeconds(5));

        // Create an isolated test application.
        using var baseFactory = new TestApiFactory();

        using var factory = baseFactory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureTestServices(services =>
            {
                // Configure the existing typed HTTP client
                // to use our fake slow HTTP transport.
                services
                    .AddHttpClient<AppointmentApiClient>(client =>
                    {
                        client.BaseAddress =
                            new Uri("https://example.test/");
                    })
                    .ConfigurePrimaryHttpMessageHandler(() => handler);
            });
        });

        // Resolve the HTTP client from dependency injection.
        var appointmentClient =
            factory.Services.GetRequiredService<AppointmentApiClient>();

        // ACT AND ASSERT
        //
        // Every attempt exceeds the configured two-second
        // attempt timeout.
        //
        // Polly should retry the timed-out requests and
        // ultimately throw TimeoutRejectedException.
        //
        // This verifies the specific resilience failure
        // rather than accepting any exception.
        await Assert.ThrowsAsync<TimeoutRejectedException>(
            async () =>
            {
                await appointmentClient.GetAppointmentsAsync();
            });

        // One original request plus three retries.
        Assert.Equal(4, handler.RequestCount);
    }

        [Fact]
    public async Task GetAppointmentsAsync_SlowResponse_TriggersTotalRequestTimeout()
    {
        // ARRANGE
        //
        // The fake external appointment service takes five seconds
        // to respond. This is deliberately slower than the total
        // request timeout configured below.
        using var handler = new SlowHttpMessageHandler(
            TimeSpan.FromSeconds(5));

        // Create an isolated application for this test.
        //
        // We do not modify the application's production
        // timeout settings in Program.cs.
        using var baseFactory = new TestApiFactory();

        using var factory = baseFactory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureTestServices(services =>
            {
                // Reuse the application's registered HTTP client
                // and its existing resilience pipeline.
                services
                    .AddHttpClient<AppointmentApiClient>(client =>
                    {
                        client.BaseAddress =
                            new Uri("https://example.test/");
                    })
                    .ConfigurePrimaryHttpMessageHandler(() => handler);

                
                // Configure valid timeout values for the test.
                //
                // The total request timeout must be greater than
                // the individual attempt timeout.
                //
                // We allow each attempt two seconds, but limit
                // the complete operation to three seconds.
                //
                // Because retries are enabled, the overall timeout
                // can expire while a later attempt is in progress.
                services.Configure<HttpStandardResilienceOptions>(
                    "AppointmentApiClient-standard",
                    options =>
                    {
                        options.TotalRequestTimeout.Timeout =
                            TimeSpan.FromSeconds(3);

                        options.AttemptTimeout.Timeout =
                            TimeSpan.FromSeconds(2);
                    });
            });
        });

        // Obtain the typed client through dependency injection.
        var appointmentClient =
            factory.Services.GetRequiredService<AppointmentApiClient>();

        // ACT AND ASSERT
        //
        // The external service needs five seconds to respond,
        // but the entire operation is limited to three seconds.
        //
        // We expect Polly's total request timeout to terminate
        // the operation with TimeoutRejectedException.
        await Assert.ThrowsAsync<TimeoutRejectedException>(
            async () =>
            {
                await appointmentClient.GetAppointmentsAsync();
            });

        // Confirm that an HTTP request reached our fake handler.
        Assert.True(handler.RequestCount >= 1);
    }
    
    private sealed class FakeHttpMessageHandler : HttpMessageHandler
    {
        // The status code our fake external API will return.
        private readonly HttpStatusCode _statusCode;

        // Optional sequence of HTTP status codes.
        //
        // This allows a test to simulate an external service
        // returning different responses on successive requests.
        //
        // For example:
        // First request  -> 503 Service Unavailable
        // Second request -> 200 OK
        //
        // The field is nullable because existing tests do not
        // need a sequence of responses.
        private readonly Queue<HttpStatusCode>? _responseSequence;

        // Count how many HTTP requests reach this handler.
        public int RequestCount { get; private set; }

        public bool RequestReceived { get; private set; }

        public HttpMethod? ReceivedMethod { get; private set; }

        public Uri? ReceivedUri { get; private set; }

        // Constructor:
        //
        // Default to 200 OK so our original test
        // continues to work without modification.
        //
        // Other tests can supply a different status code.
        public FakeHttpMessageHandler(
            HttpStatusCode statusCode = HttpStatusCode.OK)
        {
            _statusCode = statusCode;
        }

        // STAGE 9.6 — Constructor for sequential HTTP responses.
        //
        // This constructor allows a test to supply multiple
        // HTTP status codes, such as 503 followed by 200.
        //
        // The queue will be used by SendAsync() in a later step.
        public FakeHttpMessageHandler(
            Queue<HttpStatusCode> responseSequence)
        {
            // Store the supplied queue in the handler's field.
            _responseSequence = responseSequence;

            // Provide a default status for the existing field.
            //
            // This preserves the class's existing design.
            _statusCode = HttpStatusCode.OK;
        }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            // Record the incoming HTTP request.
            RequestCount++;
            RequestReceived = true;
            ReceivedMethod = request.Method;
            ReceivedUri = request.RequestUri;

            // STAGE 9.6 — Select the HTTP response status.
            //
            // If a response sequence was supplied and still contains
            // status codes, take the next status from that queue.
            //
            // Otherwise, use the original configured status code.
            //
            // This preserves the behaviour of our existing tests.
            HttpStatusCode responseStatusCode;

            if (_responseSequence != null && _responseSequence.Count > 0)
            {
                // Dequeue removes and returns the first status code.
                responseStatusCode = _responseSequence.Dequeue();
            }
            else
            {
                // Use the original status code when no queued
                // response is available.
                responseStatusCode = _statusCode;
            }

            // Create the HTTP response using the selected status code.
            var response = new HttpResponseMessage(responseStatusCode);

            // Return the response inside an already-completed Task.
            return Task.FromResult(response);
            }
    }

    // STAGE 9.6 — Simulated slow HTTP service.
    //
    // This handler deliberately waits before returning
    // an HTTP response.
    //
    // Unlike our original fake handler, it uses Task.Delay
    // with the cancellation token supplied by HttpClient.
    //
    // This allows the resilience pipeline to interrupt
    // an HTTP attempt when its timeout expires.
    private sealed class SlowHttpMessageHandler : HttpMessageHandler
    {
        // The amount of time the fake service should wait.
        private readonly TimeSpan _responseDelay;

        // Count how many HTTP attempts reach this handler.
        public int RequestCount { get; private set; }

        // Constructor: receive the simulated response delay.
        public SlowHttpMessageHandler(TimeSpan responseDelay)
        {
            _responseDelay = responseDelay;
        }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            // Record each HTTP attempt.
            RequestCount++;

            // Simulate a slow external appointment service.
            //
            // Passing cancellationToken allows the resilience
            // pipeline to interrupt the delay when the
            // attempt timeout expires.
            await Task.Delay(_responseDelay, cancellationToken);

            // Return HTTP 200 only if the delay completes.
            return new HttpResponseMessage(HttpStatusCode.OK);
        }
     }

}
