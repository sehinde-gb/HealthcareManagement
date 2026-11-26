using System.Net;
using System.Text;
using HealthcareManagement.Api.Configuration;
using HealthcareManagement.Api.Integrations;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Logging.Abstractions;

namespace HealthcareManagement.Tests;

// STAGE 12.2 — AI service automated testing.
//
// These tests execute our existing AiService and
// OllamaClient implementations without contacting
// the external Ollama server.
public class AiServiceTests
{
    [Fact]
    public async Task AskAsync_ValidResponse_ReturnsAiAnswerResult()
    {
        // ==========================================
        // ARRANGE
        // ==========================================

        // Define the JSON response that our simulated
        // HTTP transport will return.
        string responseJson = """
            {
                "model": "qwen3:4b",
                "response": "FHIR is a healthcare interoperability standard.",
                "done": true
            }
            """;

        // Create the test-specific HTTP handler.
        // Supply the expected HTTP status and JSON body.
        using var handler = new FakeHttpMessageHandler(
            HttpStatusCode.OK,
            responseJson);

        // Configure HttpClient to use our fake handler
        // instead of its default network transport.
        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://example.test/")
        };

        // Construct our existing application HTTP client.
        var ollamaClient = new OllamaClient(httpClient);

        // Supply configuration directly from the test
        // rather than reading application settings.
        var ollamaOptions = new OllamaOptions
        {
            BaseUrl = "https://example.test/",
            Model = "qwen3:4b"
        };

        // Wrap the configuration object in IOptions.
        var options = Options.Create(ollamaOptions);

        // Supply a logger that discards log messages.
        var logger = NullLogger<AiService>.Instance;

        // Manually inject all three dependencies.
        var aiService = new AiService(
            ollamaClient,
            options,
            logger);

        // Define the question supplied to AiService.
        string question = "What is FHIR?";

        // ==========================================
        // ACT
        // ==========================================

        // Execute our existing application service.
        //
        // CancellationToken.None indicates that the
        // test is not requesting cancellation.
        AiAnswerResult result = await aiService.AskAsync(
            question,
            CancellationToken.None);

        // ==========================================
        // ASSERT
        // ==========================================

        // Verify that the application correctly
        // processed the simulated HTTP response.
        Assert.Equal("qwen3:4b", result.Model);

        Assert.Equal(
            "FHIR is a healthcare interoperability standard.",
            result.Answer);

        Assert.True(result.Done);
    }

        [Fact]
    public async Task AskAsync_ConnectionFailure_ThrowsAiUpstreamException()
    {
        // ==========================================
        // ARRANGE
        // ==========================================

        // Construct the exception that represents
        // a simulated HTTP connection failure.
        var connectionException = new HttpRequestException(
            HttpRequestError.ConnectionError,
            "Simulated connection failure.");

        // Use our new overloaded constructor.
        //
        // The handler will return a faulted Task
        // rather than an HTTP response.
        using var handler = new FakeHttpMessageHandler(
            connectionException);

        // Replace the default HTTP network transport
        // with our test-specific handler.
        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://example.test/")
        };

        // Construct our existing application HTTP client.
        var ollamaClient = new OllamaClient(httpClient);

        // Supply configuration directly from the test.
        var ollamaOptions = new OllamaOptions
        {
            BaseUrl = "https://example.test/",
            Model = "qwen3:4b"
        };

        var options = Options.Create(ollamaOptions);

        // Discard log messages during this test.
        var logger = NullLogger<AiService>.Instance;

        // Manually inject the three dependencies.
        var aiService = new AiService(
            ollamaClient,
            options,
            logger);

        string question = "What is FHIR?";

        // ==========================================
        // ACT AND ASSERT
        // ==========================================

        // Execute AskAsync and verify that AiService
        // translates HttpRequestException into
        // AiUpstreamException.
        AiUpstreamException exception =
            await Assert.ThrowsAsync<AiUpstreamException>(
                async () =>
                {
                    await aiService.AskAsync(
                        question,
                        CancellationToken.None);
                });

        // Verify the application-generated exception
        // message rather than the simulated HTTP error.
        Assert.Equal(
            "Unable to communicate with Ollama.",
            exception.Message);
    }


        [Fact]
    public async Task AskAsync_UnsuccessfulHttpStatus_ThrowsAiUpstreamException()
    {
        // ==========================================
        // ARRANGE
        // ==========================================

        // Simulate an HTTP 503 Service Unavailable
        // response from Ollama.
        //
        // The response body is empty because this test
        // targets the HTTP status validation boundary.
        using var handler = new FakeHttpMessageHandler(
            HttpStatusCode.ServiceUnavailable,
            string.Empty);

        // Use the simulated HTTP transport.
        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://example.test/")
        };

        // Construct our existing application HTTP client.
        var ollamaClient = new OllamaClient(httpClient);

        // Supply test-specific configuration.
        var ollamaOptions = new OllamaOptions
        {
            BaseUrl = "https://example.test/",
            Model = "qwen3:4b"
        };

        var options = Options.Create(ollamaOptions);

        // Discard log messages during this test.
        var logger = NullLogger<AiService>.Instance;

        // Manually inject the dependencies.
        var aiService = new AiService(
            ollamaClient,
            options,
            logger);

        string question = "What is FHIR?";

        // ==========================================
        // ACT AND ASSERT
        // ==========================================

        // Verify that AiService rejects the
        // unsuccessful HTTP status.
        AiUpstreamException exception =
            await Assert.ThrowsAsync<AiUpstreamException>(
                async () =>
                {
                    await aiService.AskAsync(
                        question,
                        CancellationToken.None);
                });

        // Verify that the exception message contains
        // the expected HTTP status code.
        Assert.Equal(
            "Ollama returned HTTP 503.",
            exception.Message);
    }


        [Fact]
    public async Task AskAsync_InvalidJson_ThrowsAiUpstreamException()
    {
        // ==========================================
        // ARRANGE
        // ==========================================

        // Supply a successful HTTP status but an
        // invalid JSON response body.
        //
        // This allows execution to pass HTTP status
        // validation and reach JSON deserialization.
        using var handler = new FakeHttpMessageHandler(
            HttpStatusCode.OK,
            "This is not valid JSON.");

        // Use our simulated HTTP transport.
        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://example.test/")
        };

        // Construct our existing application HTTP client.
        var ollamaClient = new OllamaClient(httpClient);

        // Supply test-specific configuration.
        var ollamaOptions = new OllamaOptions
        {
            BaseUrl = "https://example.test/",
            Model = "qwen3:4b"
        };

        var options = Options.Create(ollamaOptions);

        // Discard log messages during this test.
        var logger = NullLogger<AiService>.Instance;

        // Manually inject the dependencies.
        var aiService = new AiService(
            ollamaClient,
            options,
            logger);

        string question = "What is FHIR?";

        // ==========================================
        // ACT AND ASSERT
        // ==========================================

        // Verify that AiService translates the
        // JsonException into an AiUpstreamException.
        AiUpstreamException exception =
            await Assert.ThrowsAsync<AiUpstreamException>(
                async () =>
                {
                    await aiService.AskAsync(
                        question,
                        CancellationToken.None);
                });

        // Verify the application-generated
        // exception message.
        Assert.Equal(
            "Ollama returned invalid JSON.",
            exception.Message);
    }

    [Fact]
    public async Task AskAsync_EmptyAnswer_ThrowsAiUpstreamException()
    {
        // ==========================================
        // ARRANGE
        // ==========================================

        // Supply structurally valid JSON containing
        // an empty AI answer.
        string responseJson = """
            {
                "model": "qwen3:4b",
                "response": "",
                "done": true
            }
            """;

        // Supply HTTP 200 so that HTTP status
        // validation passes.
        using var handler = new FakeHttpMessageHandler(
            HttpStatusCode.OK,
            responseJson);

        // Use our simulated HTTP transport.
        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://example.test/")
        };

        // Construct our existing application HTTP client.
        var ollamaClient = new OllamaClient(httpClient);

        // Supply test-specific configuration.
        var ollamaOptions = new OllamaOptions
        {
            BaseUrl = "https://example.test/",
            Model = "qwen3:4b"
        };

        var options = Options.Create(ollamaOptions);

        // Discard log messages during this test.
        var logger = NullLogger<AiService>.Instance;

        // Manually inject the dependencies.
        var aiService = new AiService(
            ollamaClient,
            options,
            logger);

        string question = "What is FHIR?";

        // ==========================================
        // ACT AND ASSERT
        // ==========================================

        // Verify that AiService rejects an empty
        // AI answer.
        AiUpstreamException exception =
            await Assert.ThrowsAsync<AiUpstreamException>(
                async () =>
                {
                    await aiService.AskAsync(
                        question,
                        CancellationToken.None);
                });

        // Verify the application-generated
        // exception message.
        Assert.Equal(
            "Ollama returned an empty answer.",
            exception.Message);
    }

    [Fact]
    public async Task AskAsync_ThinkingContent_ReturnsCleanedAnswer()
    {
        // ==========================================
        // ARRANGE
        // ==========================================

        // Supply valid JSON containing thinking
        // content followed by the actual AI answer.
        //
        // Include surrounding whitespace to verify
        // that Trim() also performs its intended work.
        string responseJson = """
            {
                "model": "qwen3:4b",
                "response": "<think>Internal reasoning.</think> FHIR is a healthcare interoperability standard.  ",
                "done": true
            }
            """;

        // Supply a successful HTTP response.
        using var handler = new FakeHttpMessageHandler(
            HttpStatusCode.OK,
            responseJson);

        // Use our simulated HTTP transport.
        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://example.test/")
        };

        // Construct our existing application HTTP client.
        var ollamaClient = new OllamaClient(httpClient);

        // Supply test-specific configuration.
        var ollamaOptions = new OllamaOptions
        {
            BaseUrl = "https://example.test/",
            Model = "qwen3:4b"
        };

        var options = Options.Create(ollamaOptions);

        // Discard log messages during this test.
        var logger = NullLogger<AiService>.Instance;

        // Manually inject the dependencies.
        var aiService = new AiService(
            ollamaClient,
            options,
            logger);

        string question = "What is FHIR?";

        // ==========================================
        // ACT
        // ==========================================

        // Execute the existing application code.
        AiAnswerResult result = await aiService.AskAsync(
            question,
            CancellationToken.None);

        // ==========================================
        // ASSERT
        // ==========================================

        // Verify that thinking content and surrounding
        // whitespace have been removed.
        Assert.Equal(
            "FHIR is a healthcare interoperability standard.",
            result.Answer);

        // Verify that the other response properties
        // have been preserved.
        Assert.Equal("qwen3:4b", result.Model);
        Assert.True(result.Done);
    }

        [Fact]
    public async Task AskAsync_CallerCancellation_PropagatesCancellation()
    {
        // ==========================================
        // ARRANGE
        // ==========================================

        // Supply a valid response as the handler's
        // normal response configuration.
        string responseJson = """
            {
                "model": "qwen3:4b",
                "response": "FHIR is a healthcare interoperability standard.",
                "done": true
            }
            """;

        using var handler = new FakeHttpMessageHandler(
            HttpStatusCode.OK,
            responseJson);

        // Use our simulated HTTP transport.
        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://example.test/")
        };

        // Construct our existing application HTTP client.
        var ollamaClient = new OllamaClient(httpClient);

        // Supply test-specific configuration.
        var ollamaOptions = new OllamaOptions
        {
            BaseUrl = "https://example.test/",
            Model = "qwen3:4b"
        };

        var options = Options.Create(ollamaOptions);

        // Discard log messages during this test.
        var logger = NullLogger<AiService>.Instance;

        // Manually inject the dependencies.
        var aiService = new AiService(
            ollamaClient,
            options,
            logger);

        string question = "What is FHIR?";

        // Create a source that allows us to control
        // the cancellation state.
        using var cancellationTokenSource =
            new CancellationTokenSource();

        // Deliberately request cancellation before
        // executing AskAsync().
        cancellationTokenSource.Cancel();

        // Retrieve the cancelled token.
        CancellationToken token =
            cancellationTokenSource.Token;

        // ==========================================
        // ACT AND ASSERT
        // ==========================================

        // Verify that caller cancellation propagates
        // rather than being translated into an
        // AiUpstreamException.
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            async () =>
            {
                await aiService.AskAsync(
                    question,
                    token);
            });
    }

    // ==============================================
    // TEST-SPECIFIC HTTP HANDLER
    // ==============================================

    // Replaces the default HTTP network transport.
    //
    // This class constructs simulated HTTP responses.
    // It does not communicate with the Ollama server.
    private sealed class FakeHttpMessageHandler
    : HttpMessageHandler
    {
        // Store the HTTP status supplied by the test.
        private readonly HttpStatusCode _statusCode;

        // Store the JSON body supplied by the test.
        private readonly string _responseJson;

        // STEP 43F.1 — Optional simulated HTTP failure.
        //
        // If null, the handler returns an HTTP response.
        // If supplied, the handler returns a faulted Task.
        private readonly HttpRequestException? _exception;

        // Existing constructor for simulated HTTP responses.
        public FakeHttpMessageHandler(
            HttpStatusCode statusCode,
            string responseJson)
        {
            _statusCode = statusCode;
            _responseJson = responseJson;
        }

        // STEP 43F.1 — Constructor for simulated
        // HTTP connection failures.
        public FakeHttpMessageHandler(
            HttpRequestException exception)
        {
            // Store the exception supplied by the test.
            _exception = exception;

            // Initialize the remaining fields.
            // These values will not be used when
            // an exception has been supplied.
            _statusCode = HttpStatusCode.OK;
            _responseJson = string.Empty;
        }

            protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            // STEP 43K.4 — Handle caller cancellation.
            //
            // If cancellation has already been requested,
            // return an already-completed, cancelled Task.
            if (cancellationToken.IsCancellationRequested)
            {
                return Task.FromCanceled<HttpResponseMessage>(
                    cancellationToken);
            }

            // Simulate a failed HTTP operation.
            if (_exception is not null)
            {
                // Return an already-completed, faulted Task.
                //
                // Electrical metaphor:
                // Return a monitoring device that already
                // displays a completed operation with a fault.
                //
                // No network communication takes place.
                return Task.FromException<HttpResponseMessage>(
                    _exception);
            }

            // Construct the simulated HTTP response.
            var response = new HttpResponseMessage(_statusCode)
            {
                Content = new StringContent(
                    _responseJson,
                    Encoding.UTF8,
                    "application/json")
            };

            // Return an already-completed, successful Task.
            return Task.FromResult(response);
        }
    }
}