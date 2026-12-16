using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace LostFound.Tests;

// SR-01, SR-02 / D-01. Приметы находки видят только сотрудник и ответственный;
// регистрировать находки может только сотрудник.
public class ItemVisibilityTests : TestApi
{
    private const string HiddenText = "наклейка с котом";

    [Fact]
    public async Task User_Gets_Item_Without_Hidden_Details()
    {
        using var client = await As("user1");
        var response = await client.GetAsync("/api/items/1");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        AssertPublic(await Json(response), HiddenText);
    }

    [Fact]
    public async Task User_Catalog_Has_No_Hidden_Details()
    {
        using var client = await As("user2");
        var items = await client.GetFromJsonAsync<List<JsonElement>>("/api/items");
        Assert.NotEmpty(items!);
        Assert.All(items!, item => AssertPublic(item, HiddenText));
    }

    private static void AssertPublic(JsonElement item, string hiddenText)
    {
        Assert.False(item.TryGetProperty("hiddenDetails", out _));
        foreach (var field in item.EnumerateObject())
            if (field.Value.ValueKind == JsonValueKind.String)
                Assert.DoesNotContain(hiddenText, field.Value.GetString());
    }

    [Theory]
    [InlineData("staff1")]
    [InlineData("resp1")]
    public async Task Staff_And_Responsible_See_Hidden_Details(string login)
    {
        using var client = await As(login);
        var item = await client.GetFromJsonAsync<JsonElement>("/api/items/1");

        Assert.Contains(HiddenText, item.GetProperty("hiddenDetails").GetString());
    }

    [Theory]
    [InlineData("user1")]
    [InlineData("resp1")]
    public async Task Only_Staff_Can_Register_Item(string login)
    {
        using var client = await As(login);
        var response = await client.PostAsJsonAsync("/api/items", NewItem());
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

        // Находка не появилась: в демо-данных их три.
        using var staff = await As("staff1");
        var items = await staff.GetFromJsonAsync<List<JsonElement>>("/api/items");
        Assert.Equal(3, items!.Count);
    }

    [Fact]
    public async Task Staff_Registers_Item_And_User_Sees_It_Without_Details()
    {
        using var staff = await As("staff1");
        var created = await staff.PostAsJsonAsync("/api/items", NewItem());
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var id = (await Json(created)).GetProperty("id").GetInt32();

        using var user = await As("user1");
        var item = await user.GetFromJsonAsync<JsonElement>($"/api/items/{id}");
        Assert.Equal("Связка ключей", item.GetProperty("publicDescription").GetString());
        AssertPublic(item, "Брелок с гербом");
    }

    private static object NewItem() => new
    {
        category = "Ключи",
        foundPlace = "Холл",
        foundOn = "2026-12-06",
        publicDescription = "Связка ключей",
        hiddenDetails = "Брелок с гербом"
    };
}
