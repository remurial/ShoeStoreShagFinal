using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ShoeStore.Data;
using ShoeStore.Logic;

namespace ShoeStore.Pages;

public class LoginModel(Store store, PasswordHasher<string> hasher) : PageModel
{
    public string? Error { get; private set; }
    public string? Login { get; private set; }

    public void OnGet() { }

    public async Task<IActionResult> OnPostAsync(string? login, string? password, string? returnUrl)
    {
        Login = login;
        var result = AuthLogic.Authorize(login, password, store.FindUser,
            (hash, plain) => hasher.VerifyHashedPassword("", hash, plain) != PasswordVerificationResult.Failed);
        if (result.User is null)
        {
            Error = result.Error;
            return Page();
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.Name, result.User.Login),
            new(ClaimTypes.Role, result.User.Role),
            new("customer", result.User.CustomerId?.ToString() ?? "")
        };
        HttpContext.Session.Clear();
        await HttpContext.SignInAsync(new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)));
        return LocalRedirect(Url.IsLocalUrl(returnUrl) ? returnUrl! : "/");
    }
}
