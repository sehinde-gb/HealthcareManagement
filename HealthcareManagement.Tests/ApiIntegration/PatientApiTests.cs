using HealthcareManagement.Data;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using System.Net;
using HealthcareManagement.Api;
using System.Net.Http.Json;

namespace HealthcareManagement.Tests.ApiIntegration;

/*
    PATIENT API INTEGRATION TESTS
    =============================

    These tests exercise the application through its HTTP boundary.

    This is a larger boundary than either our unit tests or our
    repository integration tests.

    The main path being tested is:

        HttpClient
            ↓
        HTTP request
            ↓
        ASP.NET Core endpoint
            ↓
        PatientService
            ↓
        IPatientRepository
            ↓
        PatientRepository
            ↓
        HealthcareDbContext
            ↓
        EF Core
            ↓
        SQLite test database
            ↓
        HTTP response

    These tests therefore answer questions such as:

        - Does GET return the correct HTTP status and data?
        - Does POST create and persist a Patient?
        - Does PUT persist an update?
        - Does DELETE persist a deletion?
        - Does invalid input become HTTP 400?
        - Does a duplicate Patient become HTTP 409?

    The test database is:

        api-integration-test.db

    We deliberately do NOT use the normal application database.
*/

public class PatientApiTests
{
    [Fact]
    public async Task GetPatient_ApiCanBeStarted()
    {
        /*
            WebApplicationFactory<Program>
            ==============================

            WebApplicationFactory starts our ASP.NET Core application
            in a test environment.

            Program refers to the Program type generated from Program.cs.

            We exposed that type to the test project by adding:

                public partial class Program
                {
                }

            at the end of Program.cs.
        */
        var factory =
            new WebApplicationFactory<Program>();


        /*
            TEST-SPECIFIC DEPENDENCY INJECTION CONFIGURATION
            ================================================

            The normal application configures HealthcareDbContext to use:

                healthcare.db

            We do NOT want our integration tests changing that database.

            WithWebHostBuilder lets this test modify the application's
            service registrations before the test application runs.
        */
        var testFactory =
            factory.WithWebHostBuilder(builder =>
            {
                builder.ConfigureServices(services =>
                {
                    /*
                        descriptor
                        ==========

                        descriptor is NOT:

                            - HealthcareDbContext
                            - the database
                            - SQLite

                        It is the DI registration describing how:

                            DbContextOptions<HealthcareDbContext>

                        is supplied.

                        Program.cs registered options for the normal
                        application database.

                        We find that registration so that the test can
                        replace it with test-specific configuration.
                    */
                    var descriptor =
                        services.SingleOrDefault(
                            service =>
                                service.ServiceType ==
                                typeof(
                                    DbContextOptions<
                                        HealthcareDbContext>));

                    if (descriptor != null)
                    {
                        /*
                            Remove the NORMAL DbContext options registration.

                            We are not deleting a database here.

                            We are changing dependency-injection
                            configuration.
                        */
                        services.Remove(descriptor);
                    }

                    /*
                        Register test-specific DbContext configuration.

                        When DI later creates HealthcareDbContext,
                        it will receive options pointing to:

                            api-integration-test.db

                        rather than:

                            healthcare.db
                    */
                    services.AddDbContext<HealthcareDbContext>(
                        options =>
                        {
                            options.UseSqlite(
                                "Data Source=api-integration-test.db");
                        });
                });
            });


        /*
            CreateClient()
            ==============

            This creates an HttpClient connected to the test application.

            IMPORTANT:

                CreateClient() does NOT send an HTTP request.

            Methods such as:

                GetAsync()
                PostAsJsonAsync()
                PutAsJsonAsync()
                DeleteAsync()

            are what actually send requests.
        */
        var client =
            testFactory.CreateClient();


        /*
            Create a dependency-injection scope and ask DI for the
            HealthcareDbContext configured above.
        */
        using var scope =
            testFactory.Services.CreateScope();

        var context =
            scope.ServiceProvider
                .GetRequiredService<HealthcareDbContext>();


        /*
            TEST ISOLATION
            ==============

            EnsureDeleted()
                removes the previous test database/data.

            EnsureCreated()
                creates the database and schema.

            Important distinction:

                UseSqlite(...)
                    = WHICH database should EF Core use?

                EnsureDeleted()
                    = remove previous database/state

                EnsureCreated()
                    = ensure database/schema exists

            EnsureCreated() by itself does NOT clear old test data.

            We discovered this when an earlier test left Sarah in the
            database and a later GET unexpectedly returned 200 instead
            of 404.
        */
        context.Database.EnsureDeleted();
        context.Database.EnsureCreated();


        /*
            ACT

            GetAsync() actually sends:

                GET /patients/9434765919

            No Patient exists because we deliberately started with an
            empty database.
        */
        var response =
            await client.GetAsync(
                "/patients/9434765919");


        /*
            response is an HttpResponseMessage.

            It contains information returned across the HTTP boundary,
            including:

                response.StatusCode
                response.Content
        */
        string responseBody =
            await response.Content.ReadAsStringAsync();

        Console.WriteLine(responseBody);


        /*
            ASSERT

            The API contract for a Patient that does not exist is:

                HTTP 404 Not Found
        */
        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }


    [Fact]
    public async Task PostPatient_ValidPatient_ReturnsCreated()
    {
        /*
            This is a C# RegisterPatientRequest object.

            It is NOT JSON yet.
        */
        var request =
            new RegisterPatientRequest
            {
                NHSNumber = "9434765919",
                FirstName = "Sarah",
                LastName = "Jones"
            };


        var factory =
            new WebApplicationFactory<Program>();

        var testFactory =
            factory.WithWebHostBuilder(builder =>
            {
                builder.ConfigureServices(services =>
                {
                    var descriptor =
                        services.SingleOrDefault(
                            service =>
                                service.ServiceType ==
                                typeof(
                                    DbContextOptions<
                                        HealthcareDbContext>));

                    if (descriptor != null)
                    {
                        services.Remove(descriptor);
                    }

                    services.AddDbContext<HealthcareDbContext>(
                        options =>
                        {
                            options.UseSqlite(
                                "Data Source=api-integration-test.db");
                        });
                });
            });


        using var scope =
            testFactory.Services.CreateScope();

        var context =
            scope.ServiceProvider
                .GetRequiredService<HealthcareDbContext>();

        context.Database.EnsureDeleted();
        context.Database.EnsureCreated();

        var client =
            testFactory.CreateClient();


        /*
            SERIALIZATION + HTTP POST
            =========================

            PostAsJsonAsync() performs two important jobs:

                1. SERIALIZE the C# request object into JSON.
                2. SEND that JSON in an HTTP POST request.

            Flow:

                RegisterPatientRequest
                        ↓
                    serialize
                        ↓
                      JSON
                        ↓
                HTTP POST /patients
                        ↓
                  ASP.NET Core
                        ↓
                 deserialize /
                 model binding
                        ↓
                RegisterPatientRequest
                        ↓
                    endpoint
                        ↓
              new Patient(...)
        */
        var response =
            await client.PostAsJsonAsync(
                "/patients",
                request);


        /*
            The external HTTP contract for a successful creation is:

                201 Created
        */
        Assert.Equal(
            HttpStatusCode.Created,
            response.StatusCode);


        /*
            INDEPENDENT PERSISTENCE VERIFICATION
            ====================================

            We now create a NEW DI scope.

            This gives us another HealthcareDbContext object.

            The important pattern is:

                DIFFERENT HealthcareDbContext objects
                            ↓
                       SAME database

            Both are configured for:

                api-integration-test.db

            This avoids simply trusting state already tracked by the
            original EF Core context.
        */
        using var verificationScope =
            testFactory.Services.CreateScope();

        var verificationContext =
            verificationScope.ServiceProvider
                .GetRequiredService<HealthcareDbContext>();


        /*
            Read the Patient back independently from the database.
        */
        Patient? savedPatient =
            verificationContext.Patients
                .SingleOrDefault(
                    patient =>
                        patient.NHSNumber ==
                        "9434765919");


        Assert.NotNull(savedPatient);

        /*
            These assertions prove that the expected Patient data was
            persisted, not merely that the endpoint returned HTTP 201.
        */
        Assert.Equal(
            "9434765919",
            savedPatient.NHSNumber);

        Assert.Equal(
            "Sarah",
            savedPatient.FirstName);

        Assert.Equal(
            "Jones",
            savedPatient.LastName);
    }


    [Fact]
    public async Task GetPatient_ExistingPatient_ReturnsOk()
    {
        var factory =
            new WebApplicationFactory<Program>();

        var testFactory =
            factory.WithWebHostBuilder(builder =>
            {
                builder.ConfigureServices(services =>
                {
                    var descriptor =
                        services.SingleOrDefault(
                            service =>
                                service.ServiceType ==
                                typeof(
                                    DbContextOptions<
                                        HealthcareDbContext>));

                    if (descriptor != null)
                    {
                        services.Remove(descriptor);
                    }

                    services.AddDbContext<HealthcareDbContext>(
                        options =>
                        {
                            options.UseSqlite(
                                "Data Source=api-integration-test.db");
                        });
                });
            });


        using var scope =
            testFactory.Services.CreateScope();

        var context =
            scope.ServiceProvider
                .GetRequiredService<HealthcareDbContext>();

        context.Database.EnsureDeleted();
        context.Database.EnsureCreated();


        /*
            ARRANGE

            This test needs the Patient to exist BEFORE the HTTP GET.

            Therefore we persist Sarah Jones directly through the real
            repository.
        */
        var patient =
            new Patient(
                "9434765919",
                "Sarah",
                "Jones");

        var repository =
            new PatientRepository(context);

        repository.AddPatient(patient);
        repository.SaveChanges();


        var client =
            testFactory.CreateClient();


        // ACT — send the HTTP GET request.
        var response =
            await client.GetAsync(
                "/patients/9434765919");


        // First prove the HTTP status.
        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);


        /*
            RESPONSE DESERIALIZATION
            ========================

            The API sends the Patient across HTTP as JSON.

            ReadFromJsonAsync<Patient>() performs the reverse direction
            of serialization:

                HTTP response
                      ↓
                    JSON
                      ↓
                DESERIALIZE
                      ↓
                Patient C# object

            returnedPatient therefore holds a C# Patient object created
            from the JSON response body.
        */
        Patient? returnedPatient =
            await response.Content
                .ReadFromJsonAsync<Patient>();


        Assert.NotNull(returnedPatient);


        /*
            Verify that the HTTP response body contained the expected
            Patient data.
        */
        Assert.Equal(
            "9434765919",
            returnedPatient.NHSNumber);

        Assert.Equal(
            "Sarah",
            returnedPatient.FirstName);

        Assert.Equal(
            "Jones",
            returnedPatient.LastName);
    }


    [Fact]
    public async Task ChangePatientName_ExistingPatient_ReturnsNoContent()
    {
        var factory =
            new WebApplicationFactory<Program>();

        var testFactory =
            factory.WithWebHostBuilder(builder =>
            {
                builder.ConfigureServices(services =>
                {
                    var descriptor =
                        services.SingleOrDefault(
                            service =>
                                service.ServiceType ==
                                typeof(
                                    DbContextOptions<
                                        HealthcareDbContext>));

                    if (descriptor != null)
                    {
                        services.Remove(descriptor);
                    }

                    services.AddDbContext<HealthcareDbContext>(
                        options =>
                        {
                            options.UseSqlite(
                                "Data Source=api-integration-test.db");
                        });
                });
            });


        using var scope =
            testFactory.Services.CreateScope();

        var context =
            scope.ServiceProvider
                .GetRequiredService<HealthcareDbContext>();

        context.Database.EnsureDeleted();
        context.Database.EnsureCreated();


        /*
            ARRANGE — BEFORE STATE

            Persist:

                9434765919 | Sarah | Jones
        */
        var patient =
            new Patient(
                "9434765919",
                "Sarah",
                "Jones");

        var repository =
            new PatientRepository(context);

        repository.AddPatient(patient);
        repository.SaveChanges();


        var client =
            testFactory.CreateClient();


        /*
            This request describes the desired new name.

            It is still a C# object at this point.

            DATABASE BEFORE:
                Sarah Jones

            REQUEST:
                Sarah Williams
        */
        var request =
            new ChangePatientNameRequest
            {
                FirstName = "Sarah",
                LastName = "Williams"
            };


        /*
            PutAsJsonAsync():

                C# ChangePatientNameRequest
                        ↓
                    serialize
                        ↓
                      JSON
                        ↓
                HTTP PUT request
                        ↓
                    endpoint
                        ↓
                ChangePatientName()
                        ↓
                  SaveChanges()
        */
        var response =
            await client.PutAsJsonAsync(
                "/patients/9434765919/name",
                request);


        /*
            Successful update API contract:

                204 No Content
        */
        Assert.Equal(
            HttpStatusCode.NoContent,
            response.StatusCode);


        /*
            Create a fresh scope/context to independently verify
            persistence.

            SAME database:
                api-integration-test.db

            DIFFERENT HealthcareDbContext object.
        */
        using var verificationScope =
            testFactory.Services.CreateScope();

        var verificationContext =
            verificationScope.ServiceProvider
                .GetRequiredService<HealthcareDbContext>();


        Patient? updatedPatient =
            verificationContext.Patients
                .SingleOrDefault(
                    patient =>
                        patient.NHSNumber ==
                        "9434765919");


        Assert.NotNull(updatedPatient);


        /*
            This is the key persistence assertion.

            We are checking data read through the fresh context rather
            than simply checking the original Patient object's state.
        */
        Assert.Equal(
            "Williams",
            updatedPatient.LastName);
    }


    [Fact]
    public async Task DeletePatient_ExistingPatient_ReturnsNoContent()
    {
        var factory =
            new WebApplicationFactory<Program>();

        var testFactory =
            factory.WithWebHostBuilder(builder =>
            {
                builder.ConfigureServices(services =>
                {
                    var descriptor =
                        services.SingleOrDefault(
                            service =>
                                service.ServiceType ==
                                typeof(
                                    DbContextOptions<
                                        HealthcareDbContext>));

                    if (descriptor != null)
                    {
                        services.Remove(descriptor);
                    }

                    services.AddDbContext<HealthcareDbContext>(
                        options =>
                        {
                            options.UseSqlite(
                                "Data Source=api-integration-test.db");
                        });
                });
            });


        using var scope =
            testFactory.Services.CreateScope();

        var context =
            scope.ServiceProvider
                .GetRequiredService<HealthcareDbContext>();

        context.Database.EnsureDeleted();
        context.Database.EnsureCreated();


        /*
            ARRANGE — establish the Patient that will be deleted.
        */
        var patient =
            new Patient(
                "9434765919",
                "Sarah",
                "Jones");

        var repository =
            new PatientRepository(context);

        repository.AddPatient(patient);
        repository.SaveChanges();


        var client =
            testFactory.CreateClient();


        /*
            ACT

            The NHS number is part of the URL, so this DELETE does not
            require a request DTO.

            DeleteAsync() sends the HTTP request.
        */
        var response =
            await client.DeleteAsync(
                "/patients/9434765919");


        /*
            Successful delete API contract:

                204 No Content
        */
        Assert.Equal(
            HttpStatusCode.NoContent,
            response.StatusCode);


        /*
            Use a fresh HealthcareDbContext object to inspect the same
            SQLite database independently.
        */
        using var verificationScope =
            testFactory.Services.CreateScope();

        var verificationContext =
            verificationScope.ServiceProvider
                .GetRequiredService<HealthcareDbContext>();


        Patient? deletedPatient =
            verificationContext.Patients
                .SingleOrDefault(
                    patient =>
                        patient.NHSNumber ==
                        "9434765919");


        /*
            If the DELETE really persisted, the fresh database query
            should find nothing.

            Therefore:

                deletedPatient == null
        */
        Assert.Null(deletedPatient);
    }


    [Fact]
    public async Task PostPatient_InvalidPatient_ReturnsBadRequest()
    {
        var factory =
            new WebApplicationFactory<Program>();

        var testFactory =
            factory.WithWebHostBuilder(builder =>
            {
                builder.ConfigureServices(services =>
                {
                    var descriptor =
                        services.SingleOrDefault(
                            service =>
                                service.ServiceType ==
                                typeof(
                                    DbContextOptions<
                                        HealthcareDbContext>));

                    if (descriptor != null)
                    {
                        services.Remove(descriptor);
                    }

                    services.AddDbContext<HealthcareDbContext>(
                        options =>
                        {
                            options.UseSqlite(
                                "Data Source=api-integration-test.db");
                        });
                });
            });


        using var scope =
            testFactory.Services.CreateScope();

        var context =
            scope.ServiceProvider
                .GetRequiredService<HealthcareDbContext>();

        /*
            Even though this test expects the request to be rejected,
            the test still controls its own starting database state.

            Integration tests should not depend on data left behind
            by another test.
        */
        context.Database.EnsureDeleted();
        context.Database.EnsureCreated();


        var client =
            testFactory.CreateClient();


        /*
            REPRESENTATIVE INVALID INPUT

            RegisterPatientRequest requires a 10-digit NHS number.

            "123" deliberately violates that rule.

            We are NOT trying to repeat every validation-rule test here.

            The API integration question is:

                "When invalid input reaches the HTTP API,
                 does the API expose the failure as HTTP 400?"
        */
        var request =
            new RegisterPatientRequest
            {
                NHSNumber = "123",
                FirstName = "Sarah",
                LastName = "Jones"
            };


        var response =
            await client.PostAsJsonAsync(
                "/patients",
                request);


        /*
            INTERNAL behaviour and EXTERNAL API behaviour are different
            layers.

            Internally:
                validation fails

            Program.cs translates that outcome into:

                Results.BadRequest(...)

            Externally:
                HTTP 400 Bad Request

            At this layer we therefore assert the HTTP status rather
            than expecting a C# exception from HttpClient.
        */
        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }


    [Fact]
    public async Task PostPatient_DuplicatePatient_ReturnsConflict()
    {
        var factory =
            new WebApplicationFactory<Program>();

        var testFactory =
            factory.WithWebHostBuilder(builder =>
            {
                builder.ConfigureServices(services =>
                {
                    var descriptor =
                        services.SingleOrDefault(
                            service =>
                                service.ServiceType ==
                                typeof(
                                    DbContextOptions<
                                        HealthcareDbContext>));

                    if (descriptor != null)
                    {
                        services.Remove(descriptor);
                    }

                    services.AddDbContext<HealthcareDbContext>(
                        options =>
                        {
                            options.UseSqlite(
                                "Data Source=api-integration-test.db");
                        });
                });
            });


        using var scope =
            testFactory.Services.CreateScope();

        var context =
            scope.ServiceProvider
                .GetRequiredService<HealthcareDbContext>();

        context.Database.EnsureDeleted();
        context.Database.EnsureCreated();


        /*
            ARRANGE

            First establish an existing Patient in SQLite.
        */
        var patient =
            new Patient(
                "9434765919",
                "Sarah",
                "Jones");

        var repository =
            new PatientRepository(context);

        repository.AddPatient(patient);
        repository.SaveChanges();


        var client =
            testFactory.CreateClient();


        /*
            Now create a registration request containing the SAME
            NHS number.

            DATABASE:
                9434765919 already exists

            REQUEST:
                NHSNumber = 9434765919

            This establishes the duplicate condition.
        */
        var request =
            new RegisterPatientRequest
            {
                NHSNumber = "9434765919",
                FirstName = "Sarah",
                LastName = "Jones"
            };


        var response =
            await client.PostAsJsonAsync(
                "/patients",
                request);


        /*
            INTERNAL APPLICATION:

                duplicate detected
                       ↓
                DuplicatePatientException

            Program.cs translates this internal condition into the
            external HTTP contract:

                Results.Conflict(...)
                       ↓
                HTTP 409 Conflict

            The HttpClient therefore observes HTTP 409 rather than
            receiving a C# DuplicatePatientException.
        */
        Assert.Equal(
            HttpStatusCode.Conflict,
            response.StatusCode);
    }
}