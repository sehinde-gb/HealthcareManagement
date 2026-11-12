
using Microsoft.AspNetCore.Diagnostics;

namespace HealthcareManagement.Api;

/*
    CENTRALISED PATIENT EXCEPTION HANDLER
    =====================================

    Implements ASP.NET Core's IExceptionHandler interface.

    Responsibilities:

    1. Translate application exceptions into HTTP status codes.
    2. Record structured exception logs.
    3. Return safe HTTP error responses.
    4. Tell ASP.NET Core that the exception was handled.

    The handler will be registered through dependency
    injection and activated by exception-handling middleware.
*/

public sealed class PatientExceptionHandler : IExceptionHandler
{
    private readonly ILogger<PatientExceptionHandler> _logger;

    /*
        CONSTRUCTOR DEPENDENCY INJECTION
        ================================

        ASP.NET Core supplies the logger when creating
        this exception handler.
    */

    public PatientExceptionHandler(
        ILogger<PatientExceptionHandler> logger)
    {
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        /*
            EXCEPTION-TO-HTTP MAPPING
            =========================

            Translate known application exceptions into
            appropriate HTTP response status codes.

            Unexpected exceptions become HTTP 500.
        */

        int statusCode = exception switch
        {
            /*
                Patient requested does not exist.
            */
            PatientNotFoundException =>
                StatusCodes.Status404NotFound,

            /*
                Patient already exists.
            */
            DuplicatePatientException =>
                StatusCodes.Status409Conflict,

            /*
                ASP.NET Core rejected an invalid HTTP request,
                such as a missing required query parameter.

                Preserve the HTTP status supplied by the framework
                rather than incorrectly converting it to HTTP 500.
            */
            BadHttpRequestException badRequest =>
                badRequest.StatusCode,

            /*
                Application argument validation failed.
            */
            ArgumentException =>
                StatusCodes.Status400BadRequest,

            /*
                Unexpected exceptions represent server failures.
            */
            _ =>
                StatusCodes.Status500InternalServerError
        };
        /*
            SELECT LOGGING SEVERITY
            =======================

            Expected application conditions do not all
            require Error-level logging.

            404 -> Information
            400 -> Warning
            409 -> Warning
            500 -> Error
        */

        LogLevel logLevel = statusCode switch
        {
            StatusCodes.Status404NotFound =>
                LogLevel.Information,

            StatusCodes.Status400BadRequest =>
                LogLevel.Warning,

            StatusCodes.Status409Conflict =>
                LogLevel.Warning,

            _ =>
                LogLevel.Error
        };

        /*
            WRITE STRUCTURED LOG ENTRY
            ==========================

            Preserve the exception and named properties.

            The selected log level determines the
            severity assigned to the event.

            The exception argument also allows the
            logging provider to capture its stack trace.
        */

    
        /*
            PRIVACY-SAFE STRUCTURED LOGGING
            ===============================

            Retrieve the endpoint's route template instead
            of recording the actual request URL.

            Example:

            Actual request:
                /patients/9434765919

            Logged route:
                /patients/{nhsNumber}

            This avoids unnecessarily exposing patient
            identifiers in application logs.

            If the endpoint has no route template,
            use a generic label instead.
        */
        string routeTemplate =
            (httpContext.GetEndpoint() as RouteEndpoint)?
                .RoutePattern.RawText
            ?? "Unknown endpoint";

        /*
            Write the structured log entry using the
            route template rather than Request.Path.

            Preserve the existing log level, exception,
            HTTP status code and exception type.
        */
        _logger.Log(
            logLevel,
            exception,
            "API request failed. Route: {RouteTemplate}, StatusCode: {StatusCode}, ExceptionType: {ExceptionType}",
            routeTemplate,
            statusCode,
            exception.GetType().Name);


        /*
            HTTP ERROR RESPONSE
            ===================

            Return the appropriate HTTP status code.

            Unexpected internal exception details must
            not be exposed to API clients.
        */

        httpContext.Response.StatusCode = statusCode;

        string message = statusCode == 500
            ? "An unexpected server error occurred."
            : exception.Message;

        await httpContext.Response.WriteAsJsonAsync(
            message,
            cancellationToken);

        /*
            REPORT EXCEPTION AS HANDLED
            ===========================

            Returning true tells ASP.NET Core that this
            handler has successfully processed the exception.

            This is important for .NET 10's exception
            diagnostic-suppression behaviour.
        */

        return true;
    }
}

