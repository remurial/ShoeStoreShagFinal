using System.Net;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace ShoeStore.BlackBoxTests;

[TestFixture]
public class SiteTests
{
    private static readonly string Url = Environment.GetEnvironmentVariable("SHOESTORE_URL") ?? "http://localhost:5000";

    private static HttpClient Client() => new(new HttpClientHandler { CookieContainer = new CookieContainer() }) { BaseAddress = new Uri(Url) };

    private static async Task<string> Text(HttpResponseMessage response) =>
        WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());

    private static async Task<HttpResponseMessage> Login(HttpClient client, string login, string password)
    {
        var page = await client.GetStringAsync("/Login");
        var token = Regex.Match(page, "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"").Groups[1].Value;
        return await client.PostAsync("/Login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["login"] = login,
            ["password"] = password,
            ["__RequestVerificationToken"] = token
        }));
    }

    [Test]
    public async Task Login_Admin_SeesProductsMenu()
    {
        using var client = Client();
        Assert.That(await Text(await Login(client, "admin", "Admin123!")), Does.Contain("href=\"/Admin/Products\""));
    }

    [Test]
    public async Task Login_WrongPassword_ShowsMessage()
    {
        using var client = Client();
        Assert.That(await Text(await Login(client, "admin", "wrong")), Does.Contain("Неверный логин или пароль"));
    }

    [Test]
    public async Task Search_ByArticle_ShowsOnlyMatch()
    {
        using var client = Client();
        var page = await Text(await client.GetAsync("/?search=SH-201"));
        Assert.That(page, Does.Contain("Ботинки Nord"));
        Assert.That(page, Does.Not.Contain("Кеды Street"));
    }

    [Test]
    public async Task Sort_ByPrice_CheapestFirst()
    {
        using var client = Client();
        var page = await Text(await client.GetAsync("/?sort=price_asc"));
        Assert.That(page.IndexOf("Крем для обуви"), Is.LessThan(page.IndexOf("Ботинки Nord")));
    }

    [Test]
    public async Task AdminPage_Customer_GetsAccessDenied()
    {
        using var client = Client();
        await Login(client, "client", "Client123!");
        Assert.That(await Text(await client.GetAsync("/Admin/Products")), Does.Contain("нет доступа"));
    }

    [Test]
    public async Task UnknownPage_ShowsFriendly404()
    {
        using var client = Client();
        var response = await client.GetAsync("/no-such-page");
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That(await Text(response), Does.Contain("Страница не найдена"));
    }
}
