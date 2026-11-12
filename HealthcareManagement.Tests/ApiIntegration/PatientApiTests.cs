using HealthcareManagement.Data;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using System.Net;
using HealthcareManagement.Api;
using System.Net.Http.Json;
using System;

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

        /*
            Use our dedicated test application factory.

            This supplies the test JWT signing key
            without relying on development User Secrets.
        */

        var factory =
            new TestApiFactory();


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
       /*
        CREATE AN AUTHENTICATED TEST CLIENT
        ===================================

        CreateClient() creates an HttpClient connected
        to our test API.

        GenerateToken() creates a signed JWT representing
        an authenticated regular user.

        DefaultRequestHeaders.Authorization adds that
        JWT to subsequent requests from this client.

        The API will still validate the JWT normally.
    */

    var client =
        testFactory.CreateClient();

        /*
            AUTHENTICATE THE GET REQUEST
            ============================

            Generate a JWT representing an authenticated
            regular user.

            TestJwtTokenGenerator signs the token using
            our automated-test signing key.

            The JWT authentication handler validates the
            token using the matching key configured through
            TestApiFactory.

            GET /patients/{nhsNumber} requires authentication,
            but does not require the Administrator role.
        */

        string jwt = TestJwtTokenGenerator.GenerateToken();

        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue(
                "Bearer",
                jwt);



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


       /*
        Use the dedicated test API factory so JWT
        validation uses the automated-test signing key.
        */
        var factory =
            new TestApiFactory();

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
            AUTHENTICATE THE TEST REQUEST
            =============================

            Generate a JWT signed with our automated-test key.

            The API's JWT authentication handler will validate
            this token using the matching key supplied by TestApiFactory.

            POST /patients requires an authenticated user.
            An Administrator role is not required.
        */

        string jwt = TestJwtTokenGenerator.GenerateToken();

        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue(
                "Bearer",
                jwt);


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
            VERIFY THE POST RESPONSE DTO
            ============================

            The API returns HTTP 201 Created with a JSON
            response body representing PatientResponse.

            ReadFromJsonAsync<PatientResponse>() deserializes
            that JSON into a new PatientResponse C# object.

            This verifies the public HTTP response separately
            from the database persistence verification below.
        */
        PatientResponse? returnedPatient =
            await response.Content
                .ReadFromJsonAsync<PatientResponse>();

        // Verify that the response contained a patient DTO.
        Assert.NotNull(returnedPatient);

        // Verify the three properties exposed by the API.
        Assert.Equal(
            "9434765919",
            returnedPatient.NHSNumber);

        Assert.Equal(
            "Sarah",
            returnedPatient.FirstName);

        Assert.Equal(
            "Jones",
            returnedPatient.LastName);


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
      /*
            AUTHENTICATED API TEST FACTORY
            ==============================

            Use TestApiFactory to supply the automated-test
            JWT signing key through application configuration.

            This keeps our integration test independent
            of the development User Secrets signing key.
        */

        var factory = new TestApiFactory();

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

    /*
        AUTHENTICATE THE GET REQUEST
        ============================

        Generate a JWT signed with the automated-test key.

        The JWT authentication handler uses the matching
        signing key configured through TestApiFactory.

        GET /patients/{nhsNumber} requires authentication,
        but does not require the Administrator role.
    */

    string jwt = TestJwtTokenGenerator.GenerateToken();

    client.DefaultRequestHeaders.Authorization =
        new System.Net.Http.Headers.AuthenticationHeaderValue(
            "Bearer",
            jwt);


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

            The API sends a PatientResponse DTO across HTTP as JSON.

            ReadFromJsonAsync<PatientResponse>() performs the reverse
            direction of serialization:

                HTTP response
                      |
                    JSON
                      |
                DESERIALIZE
                      |
                PatientResponse C# object

            returnedPatient therefore holds a PatientResponse object
            created from the JSON response body.

            This verifies the public API response contract rather
            than deserializing the response into the Patient domain entity.
        */
        PatientResponse? returnedPatient =
            await response.Content
                .ReadFromJsonAsync<PatientResponse>();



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
    public async Task SearchPatients_MultipleMatches_ReturnsOkWithMatchingPatients()
    {
        string databaseName = $"api-search-{Guid.NewGuid()}.db";

        try
            {

            // ARRANGE
            /*
                AUTHENTICATED API TEST FACTORY
                ==============================

                Use TestApiFactory to supply the automated-test
                JWT signing key through application configuration.

                This keeps our integration test independent
                of the development User Secrets signing key.
            */

            using var factory = new TestApiFactory();

            using var testFactory =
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
                                options
                                .UseSqlite($"Data Source={databaseName};Pooling=False");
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

                Therefore we persist the 3 patients within the real
                repository.
            */
            var patient1 =
                new Patient(
                    "1111111111",
                    "John",
                    "Smith");

            var patient2 =
                new Patient(
                    "2222222222",
                    "Mary",
                    "Smith");

            var patient3 =
                new Patient(
                    "3333333333",
                    "David",
                    "Jones");

            var repository =
                new PatientRepository(context);

            repository.AddPatient(patient1);
            repository.AddPatient(patient2);
            repository.AddPatient(patient3);
            repository.SaveChanges();


            using var client =
                testFactory.CreateClient();

            /*
                AUTHENTICATE THE GET REQUEST
                ============================

                Generate a JWT signed with the automated-test key.

                The JWT authentication handler uses the matching
                signing key configured through TestApiFactory.

                GET /patients/search?lastName=Smith requires authentication,
                but does not require the Administrator role.
            */

            string jwt = TestJwtTokenGenerator.GenerateToken();

            client.DefaultRequestHeaders.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue(
                    "Bearer",
                    jwt);




            // ACT
            using var response =
                await client.GetAsync("/patients/search?lastName=Smith");

            // ASSERT
            // First prove the HTTP status.
            Assert.Equal(
                HttpStatusCode.OK,
                response.StatusCode);


            /*
                RESPONSE DESERIALIZATION
                ========================

                The API sends a PatientResponse DTO across HTTP as JSON.

                ReadFromJsonAsync<PatientResponse>() performs the reverse
                direction of serialization:

                    HTTP response
                        |
                        JSON
                        |
                    DESERIALIZE
                        |
                    PatientResponse C# objects

                returnedPatient therefore holds two PatientResponse objects
                created from the JSON response body.

                This verifies the public API response contract rather
                than deserializing the response into multiple Patient domain entities.
            */

            List<PatientResponse>? returnedPatients =
            await response.Content
                .ReadFromJsonAsync<List<PatientResponse>>();

            // ASSERT — verify the number of matching patients.
            Assert.NotNull(returnedPatients);
            Assert.Equal(2, returnedPatients.Count);

            // Verify John Smith is included.
            Assert.Contains(
                returnedPatients,
                p => p.NHSNumber == "1111111111"
                    && p.FirstName == "John"
                    && p.LastName == "Smith");

            // Verify Mary Smith is included.
            Assert.Contains(
                returnedPatients,
                p => p.NHSNumber == "2222222222"
                    && p.FirstName == "Mary"
                    && p.LastName == "Smith");

            // Verify David Jones is excluded.
            Assert.DoesNotContain(
                returnedPatients,
                p => p.NHSNumber == "3333333333");



            } finally {

                File.Delete(databaseName);
            }


    }

    [Fact]
    public async Task SearchPatients_NoMatches_ReturnsOkWithEmptyCollection()
    {
        string databaseName = $"api-nomatch-{Guid.NewGuid()}.db";

        try
        {
            using var factory = new TestApiFactory();

            using var testFactory =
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
                                options
                                .UseSqlite($"Data Source={databaseName};Pooling=False");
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

                Therefore we persist the 3 patients within the real
                repository.
            */
            var patient1 =
                new Patient(
                    "1111111111",
                    "John",
                    "Smith");

            var patient2 =
                new Patient(
                    "2222222222",
                    "Mary",
                    "Smith");

            var patient3 =
                new Patient(
                    "3333333333",
                    "David",
                    "Jones");

            var repository =
                new PatientRepository(context);

            repository.AddPatient(patient1);
            repository.AddPatient(patient2);
            repository.AddPatient(patient3);
            repository.SaveChanges();


            using var client =
                testFactory.CreateClient();


            /*
                AUTHENTICATE THE GET REQUEST
                ============================

                Generate a JWT signed with the automated-test key.

                The JWT authentication handler uses the matching
                signing key configured through TestApiFactory.

                GET /patients/search?lastName=Williams requires authentication,
                but does not require the Administrator role.
            */

            string jwt = TestJwtTokenGenerator.GenerateToken();

            client.DefaultRequestHeaders.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue(
                    "Bearer",
                    jwt);




            // ACT
            using var response =
                await client.GetAsync("/patients/search?lastName=Williams");

            // ASSERT
            // First prove the HTTP status.
            Assert.Equal(
                HttpStatusCode.OK,
                response.StatusCode);


            /*
                RESPONSE DESERIALIZATION
                ========================

                The API returns a JSON array of PatientResponse DTOs.

                Because no patients have the surname Williams,
                the expected response is an empty JSON array:

                    []

                Deserializing this response should produce a
                non-null List<PatientResponse> containing zero items.
            */

            List<PatientResponse>? returnedPatients =
            await response.Content
                .ReadFromJsonAsync<List<PatientResponse>>();

            // ASSERT — verify the number of matching patients.
            Assert.NotNull(returnedPatients);

           // Verifies that the collection is empty
            Assert.Empty(returnedPatients);





        } finally {
            File.Delete(databaseName);
        }

    }

    [Fact]
    public async Task SearchPatients_MissingLastName_ReturnsBadRequest()
    {
        string databaseName = $"api-nolast-{Guid.NewGuid()}.db";

        try
        {
            using var factory = new TestApiFactory();

            using var testFactory =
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
                                options
                                .UseSqlite($"Data Source={databaseName};Pooling=False");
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

            using var client =
                testFactory.CreateClient();


            /*
                AUTHENTICATE THE GET REQUEST
                ============================

                Generate a JWT signed with the automated-test key.

                The JWT authentication handler uses the matching
                signing key configured through TestApiFactory.

                GET /patients/search requires authentication,
                but does not require the Administrator role.
            */

            string jwt = TestJwtTokenGenerator.GenerateToken();

            client.DefaultRequestHeaders.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue(
                    "Bearer",
                    jwt);


            // ACT
            using var response =
                await client.GetAsync("/patients/search");


            Assert.Equal(HttpStatusCode.BadRequest,
                response.StatusCode);



        } finally {
            File.Delete(databaseName);
        }


    }

    [Fact]
    public async Task SearchPatients_WhitespaceLastName_ReturnsBadRequest()
    {

         string databaseName = $"api-white-{Guid.NewGuid()}.db";

        try
        {
            using var factory = new TestApiFactory();

            using var testFactory =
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
                                options
                                .UseSqlite($"Data Source={databaseName};Pooling=False");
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

            using var client =
                testFactory.CreateClient();


            /*
                AUTHENTICATE THE GET REQUEST
                ============================

                Generate a JWT signed with the automated-test key.

                The JWT authentication handler uses the matching
                signing key configured through TestApiFactory.

                GET /patients/search?lastName=%20%20%20 requires authentication,
                but does not require the Administrator role.
            */

            string jwt = TestJwtTokenGenerator.GenerateToken();

            client.DefaultRequestHeaders.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue(
                    "Bearer",
                    jwt);


            // ACT
            using var response =
                await client.GetAsync("/patients/search?lastName=%20%20%20");


            Assert.Equal(HttpStatusCode.BadRequest,
                response.StatusCode);



        } finally {
            File.Delete(databaseName);
        }


    }


    [Fact]
    public async Task SearchPatients_NoJwt_ReturnsUnauthorized()
    {
         string databaseName = $"api-nojwt-{Guid.NewGuid()}.db";

        try
        {
            using var factory = new TestApiFactory();

            using var testFactory =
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
                                options
                                .UseSqlite($"Data Source={databaseName};Pooling=False");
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

            using var client =
                testFactory.CreateClient();





            // ACT
            using var response =
                await client.GetAsync("/patients/search?lastName=Smith");


            Assert.Equal(HttpStatusCode.Unauthorized,
                response.StatusCode);



        } finally {
            File.Delete(databaseName);
        }


    }

    [Fact]
    public async Task SearchPatients_RegularUser_ReturnsOk()
    {
        string databaseName = $"api-regular-{Guid.NewGuid()}.db";

        try
        {
            using var factory = new TestApiFactory();

            using var testFactory =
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
                                options
                                .UseSqlite($"Data Source={databaseName};Pooling=False");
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

                Therefore we persist the 3 patients within the real
                repository.
            */
            var patient =
                new Patient(
                    "1111111111",
                    "John",
                    "Smith");



            var repository =
                new PatientRepository(context);

            repository.AddPatient(patient);

            repository.SaveChanges();


            using var client =
                testFactory.CreateClient();


            /*
                AUTHENTICATE THE GET REQUEST
                ============================

                Generate a JWT signed with the automated-test key.

                The JWT authentication handler uses the matching
                signing key configured through TestApiFactory.

                GET /patients/search?lastName=Smith requires authentication,
                but does not require the Administrator role.
            */



            string jwt = TestJwtTokenGenerator.GenerateToken(
            role: "User");

            client.DefaultRequestHeaders.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue(
                    "Bearer",
                    jwt);




            // ACT
            using var response = await client.GetAsync(
                "/patients/search?lastName=Smith");

            // ASSERT
            // First prove the HTTP status.
            Assert.Equal(
                HttpStatusCode.OK,
                response.StatusCode);


        /*
            RESPONSE DESERIALIZATION
            ========================

            The patient search endpoint always returns a JSON array.

            Even when only one patient matches, the response is
            an array containing one PatientResponse DTO.

            Deserialize the JSON array into a collection.
        */

        List<PatientResponse>? returnedPatients =
            await response.Content
                .ReadFromJsonAsync<List<PatientResponse>>();

        /*
            RESPONSE ASSERTIONS
            ===================

            Verify that the authenticated regular user receives
            exactly one matching patient.
        */

        Assert.NotNull(returnedPatients);

        // Assert.Single verifies that the collection returns exactly one patient
        PatientResponse returnedPatient =
            Assert.Single(returnedPatients);

        Assert.Equal("1111111111", returnedPatient.NHSNumber);
        Assert.Equal("John", returnedPatient.FirstName);
        Assert.Equal("Smith", returnedPatient.LastName);


        } finally {
            File.Delete(databaseName);
        }
    }


    [Fact]
    public async Task SearchPatients_CaseInsensitive_ReturnsMatchingPatient()
    {

         string databaseName = $"api-case-{Guid.NewGuid()}.db";

        try
        {
            using var factory = new TestApiFactory();

            using var testFactory =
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
                                options
                                .UseSqlite($"Data Source={databaseName};Pooling=False");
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

                Therefore we need to persist a single patient in the repository.
            */
            var patient =
                new Patient(
                    "1111111111",
                    "John",
                    "Smith");



            var repository =
                new PatientRepository(context);

            repository.AddPatient(patient);

            repository.SaveChanges();


            using var client =
                testFactory.CreateClient();


            /*
                AUTHENTICATE THE GET REQUEST
                ============================

                Generate a JWT signed with the automated-test key.

                The JWT authentication handler uses the matching
                signing key configured through TestApiFactory.

                GET /patients/search?lastName=SMITH requires authentication,
                but does not require the Administrator role.
            */



            string jwt = TestJwtTokenGenerator.GenerateToken();

            client.DefaultRequestHeaders.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue(
                    "Bearer",
                    jwt);




            // ACT
            using var response = await client.GetAsync(
                "/patients/search?lastName=SMITH");

            // ASSERT
            // First prove the HTTP status.
            Assert.Equal(
                HttpStatusCode.OK,
                response.StatusCode);


        /*
            RESPONSE DESERIALIZATION
            ========================

            The patient search endpoint always returns a JSON array.

            Even when only one patient matches, the response is
            an array containing one PatientResponse DTO.

            Deserialize the JSON array into a collection.
        */

        List<PatientResponse>? returnedPatients =
            await response.Content
                .ReadFromJsonAsync<List<PatientResponse>>();

        /*
        Verify that the authenticated request returns exactly one patient, despite the difference
        in surname capitalisation.
        */

        Assert.NotNull(returnedPatients);

        // Assert.Single verifies that the collection returns exactly one patient
        PatientResponse returnedPatient =
            Assert.Single(returnedPatients);

        Assert.Equal("1111111111", returnedPatient.NHSNumber);
        Assert.Equal("John", returnedPatient.FirstName);
        Assert.Equal("Smith", returnedPatient.LastName);


        } finally {
            File.Delete(databaseName);
        }

    }


    [Fact]
    public async Task SearchPatients_SurroundingWhitespace_ReturnsMatchingPatient()
    {
         string databaseName = $"api-whitespace-{Guid.NewGuid()}.db";

        try
        {
            using var factory = new TestApiFactory();

            using var testFactory =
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
                                options
                                .UseSqlite($"Data Source={databaseName};Pooling=False");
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

                Therefore we need to persist a single patient in the repository.
            */
            var patient =
                new Patient(
                    "1111111111",
                    "John",
                    "Smith");



            var repository =
                new PatientRepository(context);

            repository.AddPatient(patient);

            repository.SaveChanges();


            using var client =
                testFactory.CreateClient();


            /*
                AUTHENTICATE THE GET REQUEST
                ============================

                Generate a JWT signed with the automated-test key.

                The JWT authentication handler uses the matching
                signing key configured through TestApiFactory.

                GET /patients/search?lastName=%20%20Smith%20%20 requires authentication,
                but does not require the Administrator role.
            */



            string jwt = TestJwtTokenGenerator.GenerateToken();

            client.DefaultRequestHeaders.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue(
                    "Bearer",
                    jwt);




            // ACT
            using var response = await client.GetAsync(
                "/patients/search?lastName=%20%20Smith%20%20");

            // ASSERT
            // First prove the HTTP status.
            Assert.Equal(
                HttpStatusCode.OK,
                response.StatusCode);


        /*
            RESPONSE ASSERTIONS
            ===================

            Verify that the authenticated request returns
            exactly one matching patient despite the leading
            and trailing whitespace in the surname parameter.

            The repository normalises the search value before
            comparing it with the stored surname.
        */

        List<PatientResponse>? returnedPatients =
            await response.Content
                .ReadFromJsonAsync<List<PatientResponse>>();

        /*
        Verify that the authenticated request returns exactly one patient, despite the difference
        in surname capitalisation.
        */

        Assert.NotNull(returnedPatients);

        // Assert.Single verifies that the collection returns exactly one patient
        PatientResponse returnedPatient =
            Assert.Single(returnedPatients);

        Assert.Equal("1111111111", returnedPatient.NHSNumber);
        Assert.Equal("John", returnedPatient.FirstName);
        Assert.Equal("Smith", returnedPatient.LastName);


        } finally {
            File.Delete(databaseName);
        }
    }

    [Fact]
    public async Task ChangePatientName_ExistingPatient_ReturnsNoContent()
    {
        /*
            AUTHENTICATED API TEST FACTORY
            ==============================

            Use TestApiFactory to supply the automated-test
            JWT signing key through application configuration.

            This allows the JWT authentication handler to
            validate tokens generated by our test code.
        */

        var factory = new TestApiFactory();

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


        var scope =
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
            AUTHENTICATE THE PUT REQUEST
            ============================

            Generate a JWT signed with the automated-test key.

            The JWT authentication handler will validate this
            token using the matching key from TestApiFactory.

            PUT /patients/{nhsNumber}/name requires an
            authenticated user, but not the Administrator role.
        */

        string jwt = TestJwtTokenGenerator.GenerateToken();

        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue(
                "Bearer",
                jwt);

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
    public async Task ChangePatientName_PatientNotFound_ReturnsNotFound()
    {
        /*
            ARRANGE — TEST APPLICATION
            ==========================

            Start the API with the automated-test
            JWT signing key and a separate SQLite database.

            The test uses the same configuration pattern
            as the successful PUT integration test.
        */

        using var factory = new TestApiFactory();

        using var testFactory =
            factory.WithWebHostBuilder(builder =>
            {
                builder.ConfigureServices(services =>
                {
                    var descriptor =
                        services.SingleOrDefault(
                            service =>
                                service.ServiceType ==
                                typeof(DbContextOptions<HealthcareDbContext>));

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

        /*
            ARRANGE — EMPTY DATABASE
            ========================

            Recreate the test database without inserting
            any patient records.

            Therefore, patient 9434765919 does not exist.
        */

        using (var scope = testFactory.Services.CreateScope())
        {
            var context =
                scope.ServiceProvider
                    .GetRequiredService<HealthcareDbContext>();

            context.Database.EnsureDeleted();
            context.Database.EnsureCreated();
        }

        /*
            ARRANGE — AUTHENTICATED USER
            ============================

            PUT requires authentication but does not
            require the Administrator role.
        */

        var client = testFactory.CreateClient();

        string jwt =
            TestJwtTokenGenerator.GenerateToken();

        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue(
                "Bearer",
                jwt);

        /*
            ARRANGE — VALID REQUEST
            =======================

            Supply valid name values so that DTO validation
            succeeds.

            This isolates the missing-patient condition
            from request-validation failures.
        */

        var request =
            new ChangePatientNameRequest
            {
                FirstName = "Sarah",
                LastName = "Williams"
            };

        /*
            ACT
            ===

            Attempt to change the name of a patient
            who does not exist.

            Expected execution path:

            PUT endpoint
                -> PatientService.ChangePatientName()
                -> PatientNotFoundException
                -> Central exception handler
                -> HTTP 404
        */

        var response =
            await client.PutAsJsonAsync(
                "/patients/9434765919/name",
                request);

        /*
            ASSERT
            ======

            Verify that the central exception handler
            translates PatientNotFoundException into
            HTTP 404 Not Found.
        */

        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }



    [Fact]
    public async Task DeletePatient_ExistingPatient_ReturnsNoContent()
    {
       /*
            AUTHENTICATED API TEST FACTORY
            ==============================

            Use TestApiFactory to supply the automated-test
            JWT signing key through application configuration.

            This allows the JWT authentication handler to
            validate the Administrator token used by this test.
        */

        var factory = new TestApiFactory();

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
            AUTHENTICATE AND AUTHORIZE THE DELETE REQUEST
            ==============================================

            DELETE /patients/{nhsNumber} requires the
            Administrator role.

            Generate a JWT signed with our automated-test key
            and containing the Administrator role claim.

            The JWT authentication handler validates the token.

            The authorization system then checks whether the
            authenticated user has the Administrator role.
        */

        string jwt = TestJwtTokenGenerator.GenerateToken(
            role: "Administrator");

        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue(
                "Bearer",
                jwt);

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
    public async Task DeletePatient_PatientNotFound_ReturnsNotFound()
    {
        /*
            ARRANGE — TEST APPLICATION
            ==========================

            Start the API with the automated-test
            JWT signing key and a separate SQLite database.
        */

        using var factory = new TestApiFactory();

        using var testFactory =
            factory.WithWebHostBuilder(builder =>
            {
                builder.ConfigureServices(services =>
                {
                    var descriptor =
                        services.SingleOrDefault(
                            service =>
                                service.ServiceType ==
                                typeof(DbContextOptions<HealthcareDbContext>));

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

        /*
            ARRANGE — EMPTY DATABASE
            ========================

            Recreate the database without adding a Patient.

            Therefore, searching for NHS number 9434765919
            should return null.
        */

        using (var scope = testFactory.Services.CreateScope())
        {
            var context =
                scope.ServiceProvider
                    .GetRequiredService<HealthcareDbContext>();

            context.Database.EnsureDeleted();
            context.Database.EnsureCreated();
        }

        /*
            ARRANGE — AUTHENTICATED ADMINISTRATOR
            =====================================

            DELETE requires the Administrator role.
        */

        var client = testFactory.CreateClient();

        string jwt =
            TestJwtTokenGenerator.GenerateToken(
                role: "Administrator");

        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue(
                "Bearer",
                jwt);

        /*
            ACT
            ===

            Attempt to delete a patient who does not exist.

            Expected execution path:

            DELETE endpoint
                -> PatientService.DeletePatient()
                -> PatientNotFoundException
                -> Central exception handler
                -> HTTP 404
        */

        var response =
            await client.DeleteAsync(
                "/patients/9434765919");

        /*
            ASSERT
            ======

            Verify that the central exception handler
            translates PatientNotFoundException into
            HTTP 404 Not Found.
        */

        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }


    [Fact]
    public async Task PostPatient_InvalidPatient_ReturnsBadRequest()
    {
        /*
            AUTHENTICATED API TEST FACTORY
            ==============================

            Use TestApiFactory to supply the automated-test
            JWT signing key through application configuration.

            This allows the test to authenticate successfully
            before checking the API's patient validation rules.
        */

        var factory = new TestApiFactory();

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
            AUTHENTICATE THE INVALID-PATIENT POST REQUEST
            =============================================

            Generate a valid JWT using our automated-test
            signing key.

            Authentication must succeed so that this test
            can examine the application's patient validation.

            The expected HTTP 400 response must result from
            invalid patient data, not failed authentication.
        */

        string jwt = TestJwtTokenGenerator.GenerateToken();

        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue(
                "Bearer",
                jwt);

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
        /*
            AUTHENTICATED API TEST FACTORY
            ==============================

            Use TestApiFactory to supply the automated-test
            JWT signing key through application configuration.

            This allows authentication to succeed before
            the API checks for an existing patient and
            returns HTTP 409 Conflict.
        */

        var factory = new TestApiFactory();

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
            AUTHENTICATE THE DUPLICATE-PATIENT POST REQUEST
            ===============================================

            Generate a valid JWT signed with our automated-test
            signing key.

            The JWT authentication handler will validate this
            token using the matching key from TestApiFactory.

            Authentication must succeed before the application
            can check whether the patient already exists.

            The expected HTTP 409 Conflict must result from
            the duplicate-patient business rule, not from
            failed authentication.
        */

        string jwt = TestJwtTokenGenerator.GenerateToken();

        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue(
                "Bearer",
                jwt);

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
                |
                v
            DuplicatePatientException
                |
                v
            Central exception-handling middleware
                |
                v
            HTTP 409 Conflict

        The POST endpoint no longer catches
        DuplicatePatientException locally.

        The central exception handler translates the
        exception into the HTTP 409 response.

        The HttpClient therefore receives an HTTP
        response rather than a C# exception.
    */

        Assert.Equal(
            HttpStatusCode.Conflict,
            response.StatusCode);
    }


    /*
    SECURITY TEST — REQUEST WITHOUT JWT
    ===================================

    PURPOSE
    -------

    Verify that the API rejects a request to a protected
    patient endpoint when no JWT is supplied.

    SECURITY GUARD METAPHOR
    -----------------------

    The client is a visitor approaching a secure building.

    The JWT authentication handler is the security guard.

    The visitor has no security pass (JWT).

    The guard must refuse entry.

    EXPECTED RESULT
    ---------------

    HTTP 401 Unauthorized.

    This test checks authentication, not whether the
    requested patient exists in the database.
*/

    [Fact]
    public async Task GetPatient_WithoutJwt_ReturnsUnauthorized()
    {
        /*
            ARRANGE

            Create the API using our dedicated test factory.

            The factory provides the test signing key and
            starts the application in an isolated test host.
        */

        using var factory = new TestApiFactory();

        using var client = factory.CreateClient();

        /*
            IMPORTANT

            Do not generate a JWT.

            Do not add an Authorization header.

            We deliberately want an unauthenticated request.
        */

        /*
            ACT

            Attempt to access a protected patient endpoint.
        */

        var response =
            await client.GetAsync("/patients/9434765919");

        /*
            ASSERT

            Authentication must reject the request.

            The expected response is HTTP 401 Unauthorized.
        */

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    /*
    SECURITY TEST — INVALID JWT SIGNATURE
    =====================================

    PURPOSE
    -------

    Verify that the API rejects a JWT signed using
    a different key from the one it trusts.

    SECURITY GUARD METAPHOR
    -----------------------

    The visitor presents a security pass (JWT).

    The pass has the expected structure, but its
    signature was produced using an untrusted key.

    The security guard (JWT authentication handler)
    must reject the pass.

    EXPECTED RESULT
    ---------------

    HTTP 401 Unauthorized.
*/

/*
    SECURITY TEST — DEVELOPMENT TOKEN ENDPOINT
    MUST NOT BE AVAILABLE IN PRODUCTION
    ==========================================

    PURPOSE
    -------

    Verify that the temporary Administrator JWT
    generation endpoint is not registered when
    the application runs in Production.

    SECURITY GUARD METAPHOR
    -----------------------

    During development, we have a temporary desk
    that issues Administrator security passes.

    In Production, that desk must not exist.

    This test checks that the desk is absent.

    EXPECTED RESULT
    ---------------

    HTTP 404 Not Found.

    This means ASP.NET Core has no matching
    registered endpoint for the requested URL.
*/


/*
    PRODUCTION SECURITY TEST
    ========================

    Verify that all development-only JWT token
    generation endpoints are unavailable when
    the application runs in Production.

    These endpoints generate synthetic tokens
    without authenticating the caller.

    They must never be exposed in Production.

    Expected HTTP response for each endpoint:
    404 Not Found.
*/

    [Fact]
    public async Task DevelopmentTokenEndpoints_ProductionEnvironment_ReturnNotFound()
    {
        // Create our custom API integration test factory.
        // It supplies the automated-test JWT configuration.
        using var factory = new TestApiFactory();

        /*
            Create a test host configured for Production.

            This overrides the normal Development environment
            without starting the manually hosted API.
        */

        using var productionFactory =
            factory.WithWebHostBuilder(builder =>
            {
                builder.UseSetting(
                    Microsoft.AspNetCore.Hosting.WebHostDefaults.EnvironmentKey,
                    "Production");
            });

        // Start the in-memory Production test application.
        using var client = productionFactory.CreateClient();

        /*
            TEST 1: Regular JWT token endpoint.

            Production must not allow callers to generate
            synthetic regular-user tokens.
        */

        var regularTokenResponse =
            await client.GetAsync("/dev/token");

        Assert.Equal(
            HttpStatusCode.NotFound,
            regularTokenResponse.StatusCode);

        /*
            TEST 2: Expired JWT token endpoint.

            This is a learning and testing endpoint,
            not a Production API feature.
        */

        var expiredTokenResponse =
            await client.GetAsync("/dev/expired-token");

        Assert.Equal(
            HttpStatusCode.NotFound,
            expiredTokenResponse.StatusCode);

        /*
            TEST 3: Administrator JWT token endpoint.

            This is particularly important because the
            endpoint generates privileged Administrator tokens.
        */

        var administratorTokenResponse =
            await client.GetAsync("/dev/admin-token");

        Assert.Equal(
            HttpStatusCode.NotFound,
            administratorTokenResponse.StatusCode);
    }


    [Fact]
    public async Task GetPatient_InvalidJwtSignature_ReturnsUnauthorized()
    {
        /*
            ARRANGE

            Start the API using our dedicated test factory.

            TestApiFactory configures the API to trust
            TestJwtSettings.SigningKey.
        */

        using var factory = new TestApiFactory();

        using var client = factory.CreateClient();

        /*
            Generate a JWT using a DIFFERENT signing key.

            This key is deliberately not the key trusted
            by the API.

            It is test-only data, not a production secret.
        */

        string invalidJwt =
            TestJwtTokenGenerator.GenerateToken(
                signingKeyOverride:
                    "Different-Automated-Test-Signing-Key-2026-Only!");

        /*
            Attach the invalid-signature JWT to the request.

            The request still uses the Bearer authentication
            scheme, but the signature must fail verification.
        */

        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue(
                "Bearer",
                invalidJwt);

        /*
            ACT

            Attempt to retrieve a patient using the JWT
            with the untrusted signature.
        */

        var response =
            await client.GetAsync("/patients/9434765919");

        /*
            ASSERT

            The JWT authentication handler must reject
            the invalid signature.

            The expected response is HTTP 401 Unauthorized.
        */

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    /*
    SECURITY TEST — EXPIRED JWT
    ===========================

    PURPOSE
    -------

    Verify that the API rejects a JWT whose
    expiration time has passed.

    SECURITY GUARD METAPHOR
    -----------------------

    The visitor presents a genuine security pass.

    The signature is valid, but the pass has expired.

    The security guard must refuse entry.

    EXPECTED RESULT
    ---------------

    HTTP 401 Unauthorized.
*/

    [Fact]
    public async Task GetPatient_ExpiredJwt_ReturnsUnauthorized()
    {
        /*
            ARRANGE

            Create the API using our dedicated test factory.

            The API trusts the normal automated-test
            JWT signing key.
        */

        using var factory = new TestApiFactory();

        using var client = factory.CreateClient();

        /*
            CREATE AN EXPIRED JWT
            =====================

            The token became valid 30 minutes ago.

            The token expired 20 minutes ago.

            This is well beyond the default five-minute
            clock tolerance used during JWT validation.

            Both times are calculated from the same
            UTC reference to ensure consistency.
        */

        DateTime now = DateTime.UtcNow;

        string expiredJwt =
            TestJwtTokenGenerator.GenerateToken(
                notBeforeOverride: now.AddMinutes(-30),
                expiresOverride: now.AddMinutes(-20));

        /*
            Attach the expired JWT to the HTTP request.

            The token has a genuine signature, but
            its validity period has ended.
        */

        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue(
                "Bearer",
                expiredJwt);

        /*
            ACT

            Attempt to retrieve a patient using
            the expired JWT.
        */

        var response =
            await client.GetAsync("/patients/9434765919");

        /*
            ASSERT

            The JWT authentication handler must
            reject the expired token.

            Expected response: HTTP 401 Unauthorized.
        */

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    /*
    SECURITY TEST — REGULAR USER CANNOT DELETE PATIENT
    ==================================================

    PURPOSE
    -------

    Verify that a user with a valid JWT but without
    the Administrator role cannot delete a patient.

    SECURITY GUARD METAPHOR
    -----------------------

    The visitor presents a genuine, unexpired pass.

    The security guard authenticates the visitor.

    However, the visitor attempts to enter an
    Administrator-only area.

    The authorization system checks the visitor's
    permissions and refuses access.

    EXPECTED RESULT
    ---------------

    HTTP 403 Forbidden.

    This is different from HTTP 401 Unauthorized:

        401 = Authentication failed or is missing.
        403 = Authentication succeeded, but the
              required permission is missing.
*/

    /*
    SECURITY TEST — FORBIDDEN DELETE MUST NOT REMOVE PATIENT
    ========================================================

    Verify two separate security requirements:

    1. A regular user cannot delete a patient.
       Expected HTTP response: 403 Forbidden.

    2. The patient remains in the database after
       the rejected DELETE request.

    SECURITY GUARD METAPHOR
    -----------------------

    A visitor presents a genuine security pass.

    The guard recognises the visitor but refuses
    access to the Administrator-only records room.

    We then inspect the records room to confirm
    that the patient record is still present.
*/

    [Fact]
    public async Task DeletePatient_RegularUser_ReturnsForbidden()
    {
        /*
            ARRANGE — Create the test API factory.
        */

        using var factory = new TestApiFactory();

        /*
            Override the application's database registration.

            This directs the API to our disposable SQLite
            integration-test database rather than the
            normal development database.
        */

        using var testFactory =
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

        /*
            ARRANGE — Prepare the test database.

            Delete and recreate the disposable database
            so that this test starts with a known state.
        */

        using (var setupScope = testFactory.Services.CreateScope())
        {
            var setupContext =
                setupScope.ServiceProvider
                    .GetRequiredService<HealthcareDbContext>();

            setupContext.Database.EnsureDeleted();
            setupContext.Database.EnsureCreated();

            /*
                Create a patient that the regular user
                will attempt to delete.
            */

            var patient =
                new Patient(
                    "9434765919",
                    "Sarah",
                    "Jones");

            var repository =
                new PatientRepository(setupContext);

            repository.AddPatient(patient);
            repository.SaveChanges();

            /*
                Confirm the patient exists before
                sending the HTTP DELETE request.
            */

            var existingPatient =
                repository.FindPatient("9434765919");

            Assert.NotNull(existingPatient);
        }

        /*
            ARRANGE — Create an HTTP client.

            Generate a valid JWT without the
            Administrator role.
        */

        using var client = testFactory.CreateClient();

        string regularUserJwt =
            TestJwtTokenGenerator.GenerateToken();

        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue(
                "Bearer",
                regularUserJwt);

        /*
            ACT — Attempt to delete the patient.

            Authentication should succeed.

            Authorization should fail because the
            JWT does not contain the Administrator role.
        */

        var response =
            await client.DeleteAsync("/patients/9434765919");

        /*
            ASSERT 1 — Check the HTTP response.

            The API must reject the request with
            HTTP 403 Forbidden.
        */

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);

        /*
            ASSERT 2 — Verify the persisted database state.

            Create a NEW dependency-injection scope.

            This gives us a fresh HealthcareDbContext
            rather than reusing the context that created
            the patient.

            We want to check the database after the
            rejected HTTP request.
        */

        using (var verificationScope =
            testFactory.Services.CreateScope())
        {
            var verificationContext =
                verificationScope.ServiceProvider
                    .GetRequiredService<HealthcareDbContext>();

            var verificationRepository =
                new PatientRepository(verificationContext);

            var patientAfterRejectedDelete =
                verificationRepository.FindPatient("9434765919");

            /*
                The patient must still exist.

                If the DELETE request somehow removed
                the patient, FindPatient would return null
                and this assertion would fail.
            */

            Assert.NotNull(patientAfterRejectedDelete);
        }
    }
}
