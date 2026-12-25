using NUnit.Framework;
using ShoeStore.Logic;

namespace ShoeStore.UnitTests;

[TestFixture]
public class LogicTests
{
    private static readonly UserAccount User = new(1, "admin", "secret", "admin", null);

    private static AuthResult Login(string? login, string? password) =>
        AuthLogic.Authorize(login, password, l => l == "admin" ? User : null, (hash, plain) => hash == plain);

    [Test]
    public void Authorize_CorrectPassword_ReturnsUser() =>
        Assert.That(Login("admin", "secret").User, Is.EqualTo(User));

    [TestCase("", "secret")]
    [TestCase("admin", "")]
    [TestCase(null, null)]
    public void Authorize_EmptyFields_ReturnsError(string? login, string? password) =>
        Assert.That(Login(login, password).Error, Is.EqualTo(AuthLogic.EmptyFields));

    [TestCase("admin", "wrong")]
    [TestCase("nobody", "secret")]
    public void Authorize_WrongData_ReturnsError(string login, string password) =>
        Assert.That(Login(login, password).Error, Is.EqualTo(AuthLogic.WrongCredentials));

    [Test]
    public void Cart_AddWithinStock_IncreasesQuantity()
    {
        var cart = new Dictionary<int, int> { [5] = 1 };
        var result = CartLogic.Add(cart, 5, 2, 10);
        Assert.That(result.Ok, Is.True);
        Assert.That(cart[5], Is.EqualTo(3));
    }

    [TestCase(0, 10)]
    [TestCase(-1, 10)]
    [TestCase(11, 10)]
    [TestCase(int.MaxValue, 10)]
    [TestCase(1, null)]
    public void Cart_InvalidRequest_DoesNotChangeCart(int quantity, int? stock)
    {
        var cart = new Dictionary<int, int>();
        Assert.That(CartLogic.Add(cart, 5, quantity, stock).Ok, Is.False);
        Assert.That(cart, Is.Empty);
    }

    [Test]
    public void Product_ValidData_NoErrors() =>
        Assert.That(ProductLogic.Validate(new("SH-900", "Тапочки", 1, 1, 500)), Is.Empty);

    [TestCase("", "Тапочки", 500)]
    [TestCase("SH-900", "", 500)]
    [TestCase("SH-900", "Тапочки", 0)]
    [TestCase("SH-900", "Тапочки", -10)]
    public void Product_InvalidData_HasOneError(string article, string name, int price) =>
        Assert.That(ProductLogic.Validate(new(article, name, 1, 1, price)), Has.Count.EqualTo(1));
}
