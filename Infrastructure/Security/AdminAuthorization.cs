using System.Security.Cryptography;
using System.Text;

namespace Bookvia.Api.Infrastructure.Security;

internal static class AdminAuthorization
{
    public static bool IsAuthorized(HttpRequest request, string? configuredToken)
    {
        var authorization = request.Headers.Authorization.ToString();
        if (string.IsNullOrEmpty(configuredToken) ||
            !authorization.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var suppliedToken = authorization["Bearer ".Length..].Trim();
        var expected = Encoding.UTF8.GetBytes(configuredToken);
        var supplied = Encoding.UTF8.GetBytes(suppliedToken);
        return expected.Length == supplied.Length &&
            CryptographicOperations.FixedTimeEquals(expected, supplied);
    }
}
