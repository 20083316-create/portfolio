using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;

namespace portfolio.Controllers;

// Signs the owner in to the editor side. The password is in User Secrets, never in the repository.
public class AccountController : Controller
{
    private readonly IConfiguration _config;

    // ASP.NET Core hands in the settings, which on this computer include User Secrets.
    public AccountController(IConfiguration config)
    {
        _config = config;
    }

    // GET /Account/Login : the sign-in form.
    [HttpGet]
    public IActionResult Login(string? returnUrl)
    {
        ViewBag.ReturnUrl = returnUrl;
        return View();
    }

    // POST /Account/Login : check the password and, if it is right, give the cookie.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(string? password, string? returnUrl)
    {
        var expected = _config["Editor:Password"] ?? "";
        var given = Encoding.UTF8.GetBytes(password ?? "");
        var wanted = Encoding.UTF8.GetBytes(expected);

        // FixedTimeEquals takes the same time whether the first letter or the last one is wrong.
        if (expected != "" && CryptographicOperations.FixedTimeEquals(given, wanted))
        {
            var identity = new ClaimsIdentity(
                new[] { new Claim(ClaimTypes.Name, "editor") },
                CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }
            return RedirectToAction("Index", "Editor");
        }

        ViewBag.Error = "Wrong password.";
        ViewBag.ReturnUrl = returnUrl;
        return View();
    }

    // POST /Account/Logout : remove the cookie.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }
}