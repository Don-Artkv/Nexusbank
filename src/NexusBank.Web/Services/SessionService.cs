using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using NexusBank.Data.Repositories;
using NexusBank.Domain.Entities;
using System.Security.Claims;

namespace NexusBank.Web.Services;

public class SessionService(IHttpContextAccessor http, IUserRepository userRepo)
{
    private User? _cached;

    public bool   IsAuthenticated => http.HttpContext?.User?.Identity?.IsAuthenticated ?? false;
    public bool   IsAdmin         => http.HttpContext?.User?.IsInRole("Admin") ?? false;
    public bool   IsBanker        => http.HttpContext?.User?.IsInRole("Banker") ?? false;
    public bool   IsStaff         => IsAdmin || IsBanker;
    public int    UserId          => int.TryParse(http.HttpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;
    public string UserName        => http.HttpContext?.User?.FindFirstValue(ClaimTypes.Name) ?? "";
    public string UserRole        => http.HttpContext?.User?.FindFirstValue(ClaimTypes.Role) ?? "";

    public async Task<User?> GetUserAsync()
    {
        if (!IsAuthenticated) return null;
        return _cached ??= await userRepo.GetByIdAsync(UserId);
    }

    public static async Task SignInAsync(HttpContext ctx, User user)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name,           user.FullName),
            new(ClaimTypes.Email,          user.Email),
            new(ClaimTypes.Role,           user.Role),
            new("Phone",                   user.Phone),
            new("AvatarColor",             user.AvatarColor),
        };
        var identity  = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);
        await ctx.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal,
            new AuthenticationProperties { IsPersistent = true, ExpiresUtc = DateTimeOffset.UtcNow.AddDays(30) });
    }
}
