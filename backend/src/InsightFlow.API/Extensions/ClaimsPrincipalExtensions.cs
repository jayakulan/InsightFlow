using System.Security.Claims;
using InsightFlow.Application.Common.Exceptions;

namespace InsightFlow.API.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static Guid GetUserId(this ClaimsPrincipal principal)
    {
        var value = principal.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? principal.FindFirstValue("sub");

        if (!Guid.TryParse(value, out var userId))
        {
            throw new UnauthorizedException("User identity claim is missing or invalid.");
        }

        return userId;
    }
}
