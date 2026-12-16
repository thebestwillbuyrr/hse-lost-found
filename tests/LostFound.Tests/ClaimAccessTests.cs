using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace LostFound.Tests;

// SR-03, SR-04 / D-02. Пользователь видит только свои заявки;
// владелец заявки определяется по токену, а не по телу запроса.
public class ClaimAccessTests : TestApi
{
    [Fact]
    public async Task Owner_Reads_Own_Claim()
    {
        using var client = await As("user1");
        var claim = await client.GetFromJsonAsync<JsonElement>("/api/claims/1");
        Assert.Equal("user1", claim.GetProperty("owner").GetString());
    }

    [Fact]
    public async Task Other_User_Gets_404_For_Someone_Elses_Claim()
    {
        using var client = await As("user2");
        var response = await client.GetAsync("/api/claims/1");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.DoesNotContain("user1@example.org", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Foreign_And_Missing_Claim_Look_The_Same()
    {
        using var client = await As("user2");
        var foreign = await client.GetAsync("/api/claims/1");
        var missing = await client.GetAsync("/api/claims/999");
        Assert.Equal(missing.StatusCode, foreign.StatusCode);
    }

    [Fact]
    public async Task My_Claims_Contain_Only_Own()
    {
        using var client = await As("user2");
        var mine = await client.GetFromJsonAsync<List<JsonElement>>("/api/claims/my");
        Assert.Empty(mine!);
    }

    [Fact]
    public async Task Responsible_Reads_Any_Claim()
    {
        using var client = await As("resp1");
        var response = await client.GetAsync("/api/claims/1");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Owner_From_Body_Is_Ignored()
    {
        using var client = await As("user2");
        var response = await client.PostAsJsonAsync("/api/claims", new
        {
            itemId = 2,
            owner = "user1",
            status = "Approved",
            description = "Мой студенческий",
            contact = "user2@example.org"
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var claim = await Json(response);
        Assert.Equal("user2", claim.GetProperty("owner").GetString());
        Assert.Equal("Pending", claim.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Only_Responsible_Sees_All_Claims_For_Item()
    {
        using var user = await As("user1");
        Assert.Equal(HttpStatusCode.Forbidden, (await user.GetAsync("/api/items/1/claims")).StatusCode);

        using var responsible = await As("resp1");
        Assert.Equal(HttpStatusCode.OK, (await responsible.GetAsync("/api/items/1/claims")).StatusCode);
    }
}
