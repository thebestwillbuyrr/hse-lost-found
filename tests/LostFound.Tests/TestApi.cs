using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace LostFound.Tests;

// Общая основа тестов. xUnit создаёт новый экземпляр класса на каждый тест,
// поэтому у каждого теста свой сервер и свои демонстрационные данные (Seed.cs):
// user1, user2 — пользователи; staff1 — сотрудник; resp1 — ответственный;
// находки 1–3; заявка 1 (user1 на находку 1, на рассмотрении).
public abstract class TestApi : IDisposable
{
    protected const string Password = "demo-only-not-secret";

    private readonly WebApplicationFactory<Program> _factory = new();

    protected HttpClient Anonymous() => _factory.CreateClient();

    protected async Task<HttpClient> As(string login)
    {
        var client = _factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new { login, password = Password });
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var token = body.GetProperty("accessToken").GetString();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    protected static async Task<JsonElement> Json(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>();

    public void Dispose()
    {
        _factory.Dispose();
        GC.SuppressFinalize(this);
    }
}
