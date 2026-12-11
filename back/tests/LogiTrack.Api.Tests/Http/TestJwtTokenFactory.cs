using System.Text;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace LogiTrack.Api.Tests.Http;

internal static class TestJwtTokenFactory
{
    internal const string Issuer = "https://logitrack.test";

    internal const string Audience = "logitrack-api-tests";

    internal const string SigningSecret = "api-tests-signing-secret-with-at-least-256-bits";

    internal const string DifferentSigningSecret = "different-test-signing-secret-at-least-256-bits";

    public static string Create(
        string role,
        Guid? driverId = null,
        DateTimeOffset? expiresAt = null,
        string? issuer = null,
        string? audience = null,
        string? signingSecret = null)
    {
        var claims = new Dictionary<string, object>
        {
            ["role"] = role
        };
        if (driverId.HasValue)
        {
            claims["driverId"] = driverId.Value.ToString();
        }

        var now = DateTime.UtcNow;
        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = issuer ?? Issuer,
            Audience = audience ?? Audience,
            Claims = claims,
            IssuedAt = now,
            Expires = (expiresAt ?? DateTimeOffset.UtcNow.AddMinutes(5)).UtcDateTime,
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingSecret ?? SigningSecret)),
                SecurityAlgorithms.HmacSha256)
        };

        return new JsonWebTokenHandler().CreateToken(descriptor);
    }

    internal static Dictionary<string, string?> AuthenticationConfiguration()
    {
        var key = Convert.ToBase64String(Encoding.UTF8.GetBytes(SigningSecret));
        return new Dictionary<string, string?>
        {
            ["Authentication:Schemes:Bearer:ValidIssuer"] = Issuer,
            ["Authentication:Schemes:Bearer:ValidAudiences:0"] = Audience,
            ["Authentication:Schemes:Bearer:SigningKeys:0:Issuer"] = Issuer,
            ["Authentication:Schemes:Bearer:SigningKeys:0:Value"] = key
        };
    }
}
