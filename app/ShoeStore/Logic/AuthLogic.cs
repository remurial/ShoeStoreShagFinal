namespace ShoeStore.Logic;

public record UserAccount(int Id, string Login, string PasswordHash, string Role, int? CustomerId);

public record AuthResult(UserAccount? User, string? Error);

public static class AuthLogic
{
    public const string EmptyFields = "Введите логин и пароль";
    public const string WrongCredentials = "Неверный логин или пароль";

    public static AuthResult Authorize(string? login, string? password,
        Func<string, UserAccount?> findUser, Func<string, string, bool> checkPassword)
    {
        if (string.IsNullOrWhiteSpace(login) || string.IsNullOrEmpty(password))
            return new(null, EmptyFields);

        var user = findUser(login.Trim());
        if (user is null)
            return new(null, WrongCredentials);

        if (!checkPassword(user.PasswordHash, password))
            return new(null, WrongCredentials);

        return new(user, null);
    }
}
