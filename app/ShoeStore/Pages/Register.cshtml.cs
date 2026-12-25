using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Npgsql;
using ShoeStore.Data;

namespace ShoeStore.Pages;

public class RegisterModel(Store store, PasswordHasher<string> hasher) : PageModel
{
    public string? Error { get; private set; }

    public void OnGet() { }

    public IActionResult OnPost(string? login, string? password, string? fullName, string? phone)
    {
        if (new[] { login, fullName, phone }.Any(string.IsNullOrWhiteSpace) || (password?.Length ?? 0) < 8
            || login!.Length > 50 || fullName!.Length > 100 || phone!.Length > 20)
        {
            Error = "Заполните все поля, пароль — не короче 8 символов";
            return Page();
        }
        if (store.FindUser(login.Trim()) is not null)
        {
            Error = "Такой логин уже занят";
            return Page();
        }
        try
        {
            store.Register(login.Trim(), hasher.HashPassword("", password!), fullName.Trim(), phone.Trim());
        }
        catch (PostgresException e) when (e.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            Error = "Покупатель с таким ФИО или телефоном уже зарегистрирован";
            return Page();
        }
        TempData["Ok"] = "Регистрация прошла успешно, войдите";
        return RedirectToPage("/Login");
    }
}
