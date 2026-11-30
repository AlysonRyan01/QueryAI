using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using QueryAI.Application.Auth.Dtos;

namespace QueryAI.Api.Extensions;

internal static class SessionClaims
{
    public const string UserId = "sub";
    public const string Name = "name";
    public const string SecurityStamp = "stamp";

    public static ClaimsPrincipal CreatePrincipal(CurrentUserDto user, Guid securityStamp)
    {
        ArgumentNullException.ThrowIfNull(user);
        var identity = new ClaimsIdentity(
            [
                new Claim(UserId, user.Id.ToString()),
                new Claim(Name, user.Name),
                new Claim(SecurityStamp, securityStamp.ToString()),
            ],
            CookieAuthenticationDefaults.AuthenticationScheme,
            Name,
            roleType: null);
        return new ClaimsPrincipal(identity);
    }

    public static Guid? GetUserId(this ClaimsPrincipal principal) =>
        Guid.TryParse(principal.FindFirst(UserId)?.Value, out var id) ? id : null;

    public static Task SignInSessionAsync(this HttpContext httpContext, AuthenticatedSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        return httpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            CreatePrincipal(session.User, session.SecurityStamp),
            new AuthenticationProperties { IsPersistent = false, AllowRefresh = true });
    }
}
