using HealthcareManagement.Api;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace HealthcareManagement.Tests;

/*
    TEST API FACTORY
    ================

    Creates an isolated ASP.NET Core application
    for automated integration testing.

    The test JWT signing key is supplied through
    application configuration before Program.cs
    reads Jwt:Key.

    This avoids depending on the development
    User Secrets signing key.
*/

public class TestApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(
        IWebHostBuilder builder)
    {
        /*
            ConfigureAppConfiguration
            =========================

            Adds test-specific configuration to the
            application started by WebApplicationFactory.

            The Jwt:Key setting will be overridden
            with our dedicated automated-test key.
        */

        builder.ConfigureAppConfiguration(
            (context, configuration) =>
            {
                var testSettings =
                    new Dictionary<string, string?>
                    {
                        ["Jwt:Key"] = TestJwtSettings.SigningKey
                    };

                configuration.AddInMemoryCollection(
                    testSettings);
            });
    }
}