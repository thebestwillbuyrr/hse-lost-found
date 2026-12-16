using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace LostFound.Tests;

// Базовые проверки: сервер отвечает, вход работает, без входа данных нет.
public class SmokeTests : TestApi
{
    [Fact]
    public async Task Public_And_Private_Responses_Set_Security_Headers()
    {
        using var user = await As("user1");
        foreach (var path in new[] { "/health", "/api/claims/my" })
        {
            using var response = await user.GetAsync(path);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal("nosniff", Assert.Single(response.Headers.GetValues("X-Content-Type-Options")));
            Assert.True(response.Headers.CacheControl?.NoStore);
        }
    }

    [Fact]
    public async Task Sixth_Login_In_One_Window_Is_Limited()
    {
        using var client = Anonymous();
        var credentials = new { login = "nobody", password = "wrong" };
        for (int i = 0; i < 5; i++)
        {
            using var attempt = await client.PostAsJsonAsync("/api/auth/login", credentials);
            Assert.Equal(HttpStatusCode.Unauthorized, attempt.StatusCode);
        }

        using var limited = await client.PostAsJsonAsync("/api/auth/login", credentials);
        Assert.Equal(HttpStatusCode.TooManyRequests, limited.StatusCode);
        using var health = await client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, health.StatusCode);
    }

    [Fact]
    public async Task Health_Is_Available_Without_Login()
    {
        using var client = Anonymous();
        var response = await client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData("/api/items")]
    [InlineData("/api/items/1")]
    [InlineData("/api/claims/my")]
    [InlineData("/api/claims/1")]
    public async Task Api_Without_Token_Returns_401(string url)
    {
        using var client = Anonymous();
        var response = await client.GetAsync(url);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("user1", "wrong-password")]
    [InlineData("nobody", "demo-only-not-secret")]
    public async Task Wrong_Login_Or_Password_Returns_Same_401(string login, string password)
    {
        using var client = Anonymous();
        var response = await client.PostAsJsonAsync("/api/auth/login", new { login, password });
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Correct_Login_Gives_Working_Token()
    {
        using var client = await As("user1");
        var response = await client.GetAsync("/api/items");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Forged_Token_Returns_401()
    {
        using var client = await As("user1");
        var token = client.DefaultRequestHeaders.Authorization!.Parameter!;
        // Меняем первый символ подписи (часть после последней точки).
        var dot = token.LastIndexOf('.');
        var changed = token[dot + 1] == 'A' ? 'B' : 'A';
        var forged = token[..(dot + 1)] + changed + token[(dot + 2)..];
        client.DefaultRequestHeaders.Authorization = new("Bearer", forged);

        var response = await client.GetAsync("/api/items");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
