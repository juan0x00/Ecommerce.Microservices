using System.Security.Claims;

namespace Ecommerce.SharedKernel.Web;

/// <summary>Lectura de claims estándar del JWT emitido por el servicio de usuarios.</summary>
public static class ClaimsPrincipalExtensions
{
    public static bool TryGetUserId(this ClaimsPrincipal principal, out Guid userId)
    {
        var value = principal.FindFirstValue("sub") ?? principal.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out userId);
    }

    public static string? GetEmail(this ClaimsPrincipal principal) =>
        principal.FindFirstValue("email") ?? principal.FindFirstValue(ClaimTypes.Email);
}
