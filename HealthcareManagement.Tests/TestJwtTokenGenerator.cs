using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace HealthcareManagement.Tests;

/*
    TEST JWT TOKEN GENERATOR
    ========================

    Creates signed JWTs for automated integration tests.

    These are test identities, not real application users.

    The generator uses the same dedicated test key
    supplied to the API by TestApiFactory.

    We can optionally assign a role to the test identity.
*/

public static class TestJwtTokenGenerator
{
    /*
    OPTIONAL SIGNING KEY OVERRIDE
    =============================

    By default, generate tokens using the normal
    automated-test signing key.

    For negative security tests, allow a different
    signing key to be supplied.

    This lets us deliberately generate a token whose
    signature the API cannot verify.

    Existing tests remain unchanged because both
    parameters are optional.
*/

/*
    OPTIONAL TOKEN EXPIRATION OVERRIDE
    ==================================

    Existing tests generate JWTs that expire
    15 minutes after creation.

    The optional expiresOverride parameter allows
    security tests to specify an earlier expiration
    time.

    This will let us verify that the API rejects
    expired JWTs without changing production code.

    Existing callers remain compatible because
    the new parameter is optional.
*/

/*
    OPTIONAL NOT-BEFORE TIME
    ========================

    A JWT can contain a not-before (nbf) time.

    This specifies the earliest time at which
    the token should be considered valid.

    For expired-token tests, we need to control
    both the not-before and expiration times.

    Existing tests remain compatible because
    the new parameter is optional.
*/

public static string GenerateToken(
    string? role = null,
    string? signingKeyOverride = null,
    DateTime? expiresOverride = null,
    DateTime? notBeforeOverride = null)
    {
        /*
            STEP 1 — CREATE THE IDENTITY CLAIMS

            Every test token identifies a synthetic user.

            A role claim is added only when requested.
        */

        var claims = new List<Claim>
        {
            new Claim(
                ClaimTypes.NameIdentifier,
                "automated-test-user"),

            new Claim(
                ClaimTypes.Name,
                "Automated Test User")
        };

        if (role != null)
        {
            claims.Add(
                new Claim(ClaimTypes.Role, role));
        }

        /*
            STEP 2 — CREATE THE SIGNING KEY

            The test API and token generator must use
            the same key for symmetric JWT signing.
        */

        /*
            SELECT THE JWT SIGNING KEY
            ==========================

            If signingKeyOverride is provided, use that key
            to sign the JWT.

            Otherwise, use the normal automated-test key.

            This allows us to test both valid and invalid
            JWT signatures without changing the API's
            authentication configuration.
        */

        string selectedSigningKey =
            signingKeyOverride ?? TestJwtSettings.SigningKey;

        byte[] keyBytes =
            Encoding.UTF8.GetBytes(selectedSigningKey);

        var signingKey =
            new SymmetricSecurityKey(keyBytes);

        var credentials =
            new SigningCredentials(
                signingKey,
                SecurityAlgorithms.HmacSha256);

        /*
            CREATE THE JWT
            ==============

            notBefore determines when the token becomes valid.

            expires determines when the token expires.

            For normal tests:
                - notBefore defaults to the current UTC time.
                - expires defaults to 15 minutes in the future.

            For expired-token tests:
                - We can specify both times in the past.
                - The expiration must be later than notBefore.

            The signing credentials remain unchanged.
        */

        var token =
        new JwtSecurityToken(
        issuer: "HealthcareManagement",
        audience: "HealthcareManagement.Api",
        claims: claims,
        notBefore: notBeforeOverride ?? DateTime.UtcNow,
        expires: expiresOverride ?? DateTime.UtcNow.AddMinutes(15),
        signingCredentials: credentials);



        /*
            STEP 4 — SERIALIZE THE TOKEN

            Convert the JWT object into the string
            used in an HTTP Authorization header.
        */

        return new JwtSecurityTokenHandler()
            .WriteToken(token);
    }
}
