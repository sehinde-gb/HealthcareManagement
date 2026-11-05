namespace HealthcareManagement.Tests;

/*
    TEST JWT SETTINGS
    =================

    This signing key is used only by automated tests.

    It is deliberately separate from the JWT signing key
    stored in the API project's development User Secrets.

    This is a fixed, non-production test fixture.

    It must never be used to sign tokens in a deployed API.
*/

public static class TestJwtSettings
{
    public const string SigningKey =
        "HealthcareManagement-Automated-Tests-Only-2026-Key!";
}