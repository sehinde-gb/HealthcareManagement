using HealthcareManagement.Api;
using System.ComponentModel.DataAnnotations;
using HealthcareManagement.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

var builder = WebApplication.CreateBuilder(args);



//
// STAGE 9.5 — Strongly typed configuration with validation
//

// Register AppointmentSettings with the Options infrastructure.
//
// Bind() maps configuration values to the C# properties.
//
// ValidateDataAnnotations() activates validation attributes,
// such as [Range], defined in AppointmentSettings.cs.
//
// ValidateOnStart() checks the configured values during
// application startup, rather than waiting until a service
// first requests the settings.
builder.Services
    .AddOptions<HealthcareManagement.Api.Configuration.AppointmentSettings>()
    .Bind(builder.Configuration.GetSection("AppointmentSettings"))
    .ValidateDataAnnotations()
    .ValidateOnStart();





// Register service and repository implementations with dependency injection
builder.Services.AddScoped<IPatientService, PatientService>();
builder.Services.AddScoped<IPatientRepository, PatientRepository>();


// STAGE 9.6 — Outbound HTTP resilience
//
// Register AppointmentApiClient as a typed HTTP client.
//
// AddStandardResilienceHandler attaches a standard
// resilience pipeline to outgoing HTTP requests.
//
// The standard pipeline includes:
// - Rate limiting
// - Total request timeout
// - Retry handling
// - Circuit breaker
// - Timeout for each individual attempt
//
// We will examine and configure these behaviours
// individually before verifying them with tests.
// STAGE 9.6 — Configure HTTP resilience.
//
// Register AppointmentApiClient as a typed HTTP client.
builder.Services
    .AddHttpClient<
        HealthcareManagement.Api.Integrations.AppointmentApiClient>()

    // Attach the standard HTTP resilience pipeline.
    .AddStandardResilienceHandler(options =>
    {
        // Allow up to three retries after the original request.
        //
        // This means a maximum of four HTTP attempts
        // if every attempt produces a retryable failure.
        options.Retry.MaxRetryAttempts = 3;
        // Base delay used by the retry strategy.
        //
        // Exponential backoff may increase the delay
        // for subsequent retries.
        //
        // Jitter can introduce variation in the timing.
        options.Retry.Delay = TimeSpan.FromMilliseconds(200);

        // STAGE 9.6 — Timeout configuration.
        //
        // TotalRequestTimeout limits the entire outgoing HTTP
        // operation, including retries and the delays between them.
        //
        // If this limit is reached, the overall operation is stopped.
        options.TotalRequestTimeout.Timeout =
            TimeSpan.FromSeconds(10);

        // AttemptTimeout limits each individual HTTP attempt.
        //
        // If an attempt takes longer than two seconds,
        // the resilience pipeline can cancel that attempt.
        //
        // The retry strategy may attempt the request again,
        // provided the total timeout has not been reached.
        options.AttemptTimeout.Timeout =
            TimeSpan.FromSeconds(2);
    });


/*
    REGISTER CENTRALISED EXCEPTION HANDLER
    ======================================

    Register our dedicated exception handler with
    ASP.NET Core's dependency-injection container.

    The exception-handling middleware will use this
    implementation once it has been activated.
*/

builder.Services.AddExceptionHandler<PatientExceptionHandler>();


/*
    FALLBACK PROBLEM DETAILS SUPPORT
    ================================

    Register ASP.NET Core's Problem Details service.

    This provides a fallback response mechanism for
    exceptions not handled by a registered IExceptionHandler.

    Our PatientExceptionHandler remains responsible
    for the application's existing JSON error responses.
*/

builder.Services.AddProblemDetails();



builder.Services.AddDbContext<HealthcareDbContext>(options =>
    options.UseSqlite("Data Source=healthcare.db"));

/*
    JWT BEARER AUTHENTICATION
    =========================

    Register the JWT bearer authentication handler.

    Configure its validation parameters using the
    application's final dependency-injection configuration.

    This ensures automated test hosts can supply their
    own JWT signing key without depending on User Secrets.

    The handler is the security guard that checks visitors in our case tokens.
*/

builder.Services.AddAuthentication(
    JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer();

/*
    Configure JWT bearer options through dependency injection.

    IConfiguration is resolved when the options are created,
    allowing the test host's configuration overrides to apply.

    The guards instructions about acceptable passes / tokens
*/

builder.Services
    .AddOptions<JwtBearerOptions>(
        JwtBearerDefaults.AuthenticationScheme)
    .Configure<Microsoft.Extensions.Configuration.IConfiguration>(
        (options, configuration) =>
        {
            string configuredJwtKey =
                configuration["Jwt:Key"]
                ?? throw new InvalidOperationException(
                    "JWT signing key is not configured.");

            byte[] configuredKeyBytes =
                Encoding.UTF8.GetBytes(configuredJwtKey);

            var configuredSigningKey =
                new SymmetricSecurityKey(configuredKeyBytes);
            // These are the detailed rules for checking the tokens
            options.TokenValidationParameters =
                new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = "HealthcareManagement",

                    ValidateAudience = true,
                    ValidAudience = "HealthcareManagement.Api",

                    ValidateLifetime = true,

                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = configuredSigningKey
                };
        });

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

// Register authorization services and define access policies.
builder.Services.AddAuthorization(options =>
{
    // This policy requires the authenticated user
    // to possess the Administrator role.
    options.AddPolicy("AdministratorOnly", policy =>
    {
        policy.RequireRole("Administrator");
    });
});


/*
    EXCEPTION-HANDLER DIAGNOSTICS
    =============================

    Our central exception handler already records
    structured application logs.

    Suppress redundant framework diagnostics for
    expected application exceptions.

    Preserve framework diagnostics for unexpected
    exceptions that may indicate genuine faults.
*/

builder.Services.Configure<
    Microsoft.AspNetCore.Builder.ExceptionHandlerOptions>(
    options =>
    {
        options.SuppressDiagnosticsCallback = context =>
            context.Exception is PatientNotFoundException
            || context.Exception is DuplicatePatientException
            || context.Exception is ArgumentException;
    });


var app = builder.Build();





// Configure the HTTP request pipeline.

/*
    DEVELOPMENT-ONLY FEATURES
    =========================

    OpenAPI and the three synthetic JWT generation
    endpoints are available only in Development.

    In Production, ASP.NET Core skips this entire
    block, so these endpoints are not registered.

    SECURITY GUARD METAPHOR
    -----------------------

    These endpoints are temporary desks that issue
    security passes for our learning exercises.

    The desks must not exist in Production.
*/

if (app.Environment.IsDevelopment())
{
    // Register OpenAPI for Development.
    app.MapOpenApi();

    /*
        DEVELOPMENT JWT SIGNING KEY
        ===========================

        Read the key used to sign our synthetic JWTs.

        Keep the secret outside source code.

        All three development token endpoints share
        this signing key.

        Production does not execute this block.

        JWT validation is configured separately
        through JwtBearerOptions.
    */

    string jwtKey = app.Configuration["Jwt:Key"]
        ?? throw new InvalidOperationException(
            "Development JWT signing key is not configured.");

    byte[] jwtKeyBytes =
        Encoding.UTF8.GetBytes(jwtKey);

    SymmetricSecurityKey signingKey =
        new SymmetricSecurityKey(jwtKeyBytes);

    /*
        REGULAR USER TOKEN
        ==================

        This endpoint exists only for JWT testing
        during Development.

        It creates a synthetic user without the
        Administrator role.
    */

    app.MapGet("/dev/token", () =>
    {
        // Identify the synthetic user.
        Claim[] claims =
        {
            new Claim(
                ClaimTypes.NameIdentifier,
                "training-user-001"),

            new Claim(
                ClaimTypes.Name,
                "Training User")
        };

        // Specify the signing algorithm and key.
        SigningCredentials signingCredentials =
            new SigningCredentials(
                signingKey,
                SecurityAlgorithms.HmacSha256);

        // Construct a JWT valid for 15 minutes.
        JwtSecurityToken token =
            new JwtSecurityToken(
                issuer: "HealthcareManagement",
                audience: "HealthcareManagement.Api",
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(15),
                signingCredentials: signingCredentials);

        // Convert the JWT into a string.
        JwtSecurityTokenHandler tokenHandler =
            new JwtSecurityTokenHandler();

        string tokenString =
            tokenHandler.WriteToken(token);

        return Results.Ok(
            new { access_token = tokenString });
    });

    /*
        EXPIRED USER TOKEN
        ==================

        Development-only endpoint for testing
        JWT expiration.

        The token expired 10 minutes ago.

        Its notBefore value is 20 minutes ago,
        ensuring the token's lifetime is valid
        structurally but already expired.
    */

    app.MapGet("/dev/expired-token", () =>
    {
        // Create a synthetic user identity.
        Claim[] claims =
        {
            new Claim(
                ClaimTypes.NameIdentifier,
                "training-user-001"),

            new Claim(
                ClaimTypes.Name,
                "Training User")
        };

        // Sign using the development signing key.
        SigningCredentials signingCredentials =
            new SigningCredentials(
                signingKey,
                SecurityAlgorithms.HmacSha256);

        // Set both times in the past.
        JwtSecurityToken token =
            new JwtSecurityToken(
                issuer: "HealthcareManagement",
                audience: "HealthcareManagement.Api",
                claims: claims,
                notBefore: DateTime.UtcNow.AddMinutes(-20),
                expires: DateTime.UtcNow.AddMinutes(-10),
                signingCredentials: signingCredentials);

        // Convert the token into a JWT string.
        JwtSecurityTokenHandler tokenHandler =
            new JwtSecurityTokenHandler();

        string tokenString =
            tokenHandler.WriteToken(token);

        return Results.Ok(
            new { access_token = tokenString });
    });

    /*
        ADMINISTRATOR TOKEN
        ===================

        Development-only endpoint for testing
        role-based authorization.

        This synthetic user has the
        Administrator role.

        SECURITY WARNING
        ----------------

        This endpoint issues privileged tokens
        without authenticating the caller.

        It must never be exposed to untrusted
        users or registered in Production.
    */

    app.MapGet("/dev/admin-token", () =>
    {
        // Create the synthetic Administrator identity.
        Claim[] claims =
        {
            new Claim(
                ClaimTypes.NameIdentifier,
                "training-admin-001"),

            new Claim(
                ClaimTypes.Name,
                "Training Administrator"),

            // The authorization policy checks this role.
            new Claim(
                ClaimTypes.Role,
                "Administrator")
        };

        // Sign the JWT using the development key.
        SigningCredentials signingCredentials =
            new SigningCredentials(
                signingKey,
                SecurityAlgorithms.HmacSha256);

        // Construct a JWT valid for 15 minutes.
        JwtSecurityToken token =
            new JwtSecurityToken(
                issuer: "HealthcareManagement",
                audience: "HealthcareManagement.Api",
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(15),
                signingCredentials: signingCredentials);

        // Convert the JWT into a string.
        JwtSecurityTokenHandler tokenHandler =
            new JwtSecurityTokenHandler();

        string tokenString =
            tokenHandler.WriteToken(token);

        return Results.Ok(
            new { access_token = tokenString });
    });
}


/*
    CENTRALISED EXCEPTION HANDLING
    ==============================

    Activate ASP.NET Core's exception-handling middleware.

    The middleware uses the registered
    PatientExceptionHandler implementation.

    PatientExceptionHandler is responsible for:

    1. Translating exceptions into HTTP status codes.
    2. Writing structured application logs.
    3. Returning safe HTTP error responses.
    4. Reporting successfully handled exceptions.

    The exception-handling middleware remains available
    in both Development and Production.
*/

app.UseExceptionHandler();


/*
    HTTP REQUEST PIPELINE
    =====================

    Redirect HTTP requests to HTTPS.

    Authenticate the caller's JWT before
    evaluating authorization requirements.
*/

app.UseHttpsRedirection();

// Authenticate incoming requests using JWT Bearer.
app.UseAuthentication();

// Check the authenticated user's permissions.
app.UseAuthorization();

/*
    PATIENT ENDPOINTS
    =================

    These endpoints are available in all
    application environments.

    Each endpoint has its own authorization
    requirement.
*/

// Retrieve a patient by NHS number.
// The caller must be authenticated.

app.MapGet("/patients/{nhsNumber}", (
    string nhsNumber,
    IPatientService patientService) =>
{
    // Ask the application service to find the patient.
    Patient? foundPatient =
        patientService.FindPatient(nhsNumber);

    // Preserve the existing 404 response if the patient does not exist.
    if (foundPatient == null)
    {
        return Results.NotFound();
    }

    // Map the Patient domain entity into the public response DTO.
    // Only the explicitly selected properties will be returned.
    // Convert the Patient domain entity into the public API response DTO.
    // The mapping rules are centralised in PatientMapper.
    PatientResponse response =
        PatientMapper.ToResponse(foundPatient);

        // Return the response DTO rather than the domain entity.
        return Results.Ok(response);
}).RequireAuthorization();


app.MapGet("/patients/search", (
    string lastName,
    IPatientService patientService) =>
    {
        // Guard against empty or whitespace
        if (string.IsNullOrWhiteSpace(lastName))
        {
            return Results.BadRequest("Surname query parameter is required.");
        }

        // Retrieve all patients matching the requested surname.
        IReadOnlyList<Patient> matchingPatients = patientService.FindPatientsByLastName(lastName);

        // Map the collection of patients to a collection of response DTOs
        var response = matchingPatients.Select(PatientMapper.ToResponse).ToList();

        // Returns Http 200 OK with the list of responses
        return Results.Ok(response);



}).RequireAuthorization();

/*
    REGISTER PATIENT
    ================

    Validate the incoming request.

    Create the Patient domain object.

    Ask the patient service to register it.

    Return the appropriate HTTP response.
*/


app.MapPost("/patients", (
    RegisterPatientRequest request,
    IPatientService patientService) =>
{
    /*
        VALIDATE REQUEST DTO
        ====================

        Check the incoming registration request against
        its data-annotation validation rules.

        Invalid request data returns HTTP 400 directly.
    */

    var validationResults =
        new List<ValidationResult>();

    bool isValid =
        Validator.TryValidateObject(
            request,
            new ValidationContext(request),
            validationResults,
            true);

    if (!isValid)
    {
        return Results.BadRequest(validationResults);
    }

    /*
        CREATE PATIENT DOMAIN ENTITY
        ============================

        The Patient constructor enforces domain rules.

        If it throws ArgumentException, the central
        exception handler returns HTTP 400.
    */

    Patient patient =
        new Patient(
            request.NHSNumber,
            request.FirstName,
            request.LastName);

    /*
        REGISTER PATIENT
        ================

        The application service handles registration
        and persistence.

        DuplicatePatientException is handled centrally
        and translated into HTTP 409 Conflict.
    */

    patientService.RegisterPatient(patient);

    /*
        MAP DOMAIN ENTITY TO RESPONSE DTO
        =================================

        Use the shared PatientMapper so that POST
        and GET follow the same mapping rules.
    */

    PatientResponse response =
        PatientMapper.ToResponse(patient);

    /*
        RETURN SUCCESSFUL RESPONSE
        ==========================

        HTTP 201 Created includes the resource URI
        and the public PatientResponse DTO.
    */

    return Results.Created(
        $"/patients/{patient.NHSNumber}",
        response);
})
.RequireAuthorization();


/*
    CHANGE PATIENT NAME
    ===================

    Validate the request and ask the patient
    service to change the patient's name.

    Only authenticated callers are permitted.
*/


app.MapPut("/patients/{nhsNumber}/name", (
    string nhsNumber,
    ChangePatientNameRequest request,
    IPatientService patientService) =>
{
    // Validate the incoming request DTO.
    var validationResults =
        new List<ValidationResult>();

    bool isValid =
        Validator.TryValidateObject(
            request,
            new ValidationContext(request),
            validationResults,
            true);

    if (!isValid)
    {
        // Invalid request data returns HTTP 400 Bad Request.
        return Results.BadRequest(validationResults);
    }

    // Ask the application service to change the patient's name.
    // PatientNotFoundException and other unhandled exceptions
    // are passed to the central exception-handling middleware.
    patientService.ChangePatientName(
        nhsNumber,
        request.FirstName,
        request.LastName);

    // Successful update returns HTTP 204 No Content.
    return Results.NoContent();
})
.RequireAuthorization();


/*
    DELETE PATIENT
    ==============

    Only authenticated users with the
    Administrator role can execute this endpoint.

    The AdministratorOnly policy is checked
    before the endpoint handler executes.
*/


app.MapDelete("/patients/{nhsNumber}", (
    string nhsNumber,
    IPatientService patientService) =>
{
    // Ask the application service to delete the patient.
    // PatientNotFoundException is handled by the
    // central exception-handling middleware.
    patientService.DeletePatient(nhsNumber);

    // A successful deletion returns HTTP 204 No Content.
    return Results.NoContent();
})
.RequireAuthorization("AdministratorOnly");


/*
    AUTHENTICATION TEST ENDPOINT
    ============================

    Temporary endpoint for testing whether
    JWT authentication succeeds.

    Only authenticated requests are allowed.
*/

app.MapGet("/secure-test", () =>
{
    return Results.Ok(
        "JWT authentication succeeded.");
})
.RequireAuthorization();

/*
    ADMINISTRATOR AUTHORIZATION TEST ENDPOINT
    =========================================

    Temporary endpoint for testing the
    AdministratorOnly authorization policy.
*/

app.MapGet("/admin-test", () =>
{
    return Results.Ok(
        "Administrator access granted.");
})
.RequireAuthorization("AdministratorOnly");

// Start the application.
app.Run();




public partial class Program
{
}
