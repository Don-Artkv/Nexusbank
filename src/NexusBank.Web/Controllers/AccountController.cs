using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using NexusBank.Services;
using NexusBank.Web.Services;

namespace NexusBank.Web.Controllers;

[Route("account")]
public class AccountController(AuthService auth, CardService cardService) : Controller
{
    [HttpPost("login")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(string login, string password, string? returnUrl)
    {
        var (user, error) = await auth.LoginAsync(login, password);
        if (user == null)
            return Redirect($"/login?error={Uri.EscapeDataString(error ?? "Ошибка")}");

        await SessionService.SignInAsync(HttpContext, user);
        return Redirect(returnUrl ?? "/dashboard");
    }

    [HttpPost("register")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(string fullName, string phone, string email, string password)
    {
        var (user, error) = await auth.RegisterAsync(fullName, phone, email, password);
        if (user == null)
            return Redirect($"/register?error={Uri.EscapeDataString(error ?? "Ошибка")}");

        await SessionService.SignInAsync(HttpContext, user);
        await cardService.CreateCardAsync(user.Id, user.FullName, "Debit");
        return Redirect("/dashboard");
    }

    [HttpPost("logout")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync("Cookies");
        return Redirect("/login");
    }
}
