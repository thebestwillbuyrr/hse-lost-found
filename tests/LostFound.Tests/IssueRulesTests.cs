using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace LostFound.Tests;

// SR-05, SR-06, SR-09 / D-03, D-04. Выдать вещь может только ответственный,
// одна вещь выдаётся один раз, выдача записывается.
public class IssueRulesTests : TestApi
{
    [Fact]
    public async Task Concurrent_Claims_Create_One_Pending_Claim()
    {
        using var user = await As("user2");
        var request = new { itemId = 3, description = "Мой зонт", contact = "demo" };
        var results = await Task.WhenAll(user.PostAsJsonAsync("/api/claims", request),
            user.PostAsJsonAsync("/api/claims", request));
        Assert.Single(results, r => r.StatusCode == HttpStatusCode.Created);
        Assert.Single(results, r => r.StatusCode == HttpStatusCode.Conflict);

        var claims = await user.GetFromJsonAsync<List<JsonElement>>("/api/claims/my");
        Assert.Single(claims!);
    }

    [Fact]
    public async Task Two_Approvals_Have_One_Winner()
    {
        using var user = await As("user2");
        var second = await user.PostAsJsonAsync("/api/claims",
            new { itemId = 1, description = "Мои наушники", contact = "demo" });
        var id = (await Json(second)).GetProperty("id").GetInt32();

        using var responsible = await As("resp1");
        var results = await Task.WhenAll(responsible.PostAsync("/api/claims/1/approve", null),
            responsible.PostAsync($"/api/claims/{id}/approve", null));
        Assert.Single(results, r => r.StatusCode == HttpStatusCode.OK);
        Assert.Single(results, r => r.StatusCode == HttpStatusCode.Conflict);

        var claims = await responsible.GetFromJsonAsync<List<JsonElement>>("/api/items/1/claims");
        var winner = Assert.Single(claims!, c => c.GetProperty("status").GetString() == "Approved");
        Assert.Single(claims!, c => c.GetProperty("status").GetString() == "Rejected");
        var item = await responsible.GetFromJsonAsync<JsonElement>("/api/items/1");
        Assert.Equal(winner.GetProperty("owner").GetString(), item.GetProperty("issuedTo").GetString());
    }

    [Theory]
    [InlineData("user1")]
    [InlineData("staff1")]
    public async Task Not_Responsible_Cannot_Approve(string login)
    {
        using var client = await As(login);
        var response = await client.PostAsync("/api/claims/1/approve", null);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

        // Вещь осталась на хранении.
        using var staff = await As("staff1");
        var item = await staff.GetFromJsonAsync<JsonElement>("/api/items/1");
        Assert.Equal("Stored", item.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Responsible_Approves_And_Issue_Is_Recorded()
    {
        using var responsible = await As("resp1");
        var response = await responsible.PostAsync("/api/claims/1/approve", null);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var item = await responsible.GetFromJsonAsync<JsonElement>("/api/items/1");
        Assert.Equal("Issued", item.GetProperty("status").GetString());
        Assert.Equal("user1", item.GetProperty("issuedTo").GetString());
        Assert.Equal("resp1", item.GetProperty("issuedBy").GetString());
        Assert.NotEqual(JsonValueKind.Null, item.GetProperty("issuedAt").ValueKind);
    }

    [Fact]
    public async Task Item_Is_Issued_Only_Once()
    {
        // Вторая заявка на ту же вещь от user2.
        using var user2 = await As("user2");
        var second = await user2.PostAsJsonAsync("/api/claims",
            new { itemId = 1, description = "Это мои наушники", contact = "user2@example.org" });
        var secondId = (await Json(second)).GetProperty("id").GetInt32();

        using var responsible = await As("resp1");
        Assert.Equal(HttpStatusCode.OK, (await responsible.PostAsync("/api/claims/1/approve", null)).StatusCode);
        var again = await responsible.PostAsync($"/api/claims/{secondId}/approve", null);
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);

        var item = await responsible.GetFromJsonAsync<JsonElement>("/api/items/1");
        Assert.Equal("user1", item.GetProperty("issuedTo").GetString());
    }

    [Fact]
    public async Task Cannot_Claim_Already_Issued_Item()
    {
        using var responsible = await As("resp1");
        await responsible.PostAsync("/api/claims/1/approve", null);

        using var user2 = await As("user2");
        var response = await user2.PostAsJsonAsync("/api/claims",
            new { itemId = 1, description = "Мои наушники", contact = "user2@example.org" });
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Issued_Item_Disappears_From_User_Catalog()
    {
        using var responsible = await As("resp1");
        await responsible.PostAsync("/api/claims/1/approve", null);

        using var user = await As("user2");
        var items = await user.GetFromJsonAsync<List<JsonElement>>("/api/items");
        Assert.DoesNotContain(items!, i => i.GetProperty("id").GetInt32() == 1);
        Assert.Equal(HttpStatusCode.NotFound, (await user.GetAsync("/api/items/1")).StatusCode);
        using var owner = await As("user1");
        Assert.Equal(HttpStatusCode.NotFound, (await owner.GetAsync("/api/items/1")).StatusCode);
        using var staff = await As("staff1");
        Assert.Equal(HttpStatusCode.OK, (await staff.GetAsync("/api/items/1")).StatusCode);
    }

    [Fact]
    public async Task Claim_Racing_With_Approval_Cannot_Remain_Pending()
    {
        using var user = await As("user2");
        using var responsible = await As("resp1");
        // Seed data: claim 1 belongs to user1 and targets item 1.
        var submit = user.PostAsJsonAsync("/api/claims",
            new { itemId = 1, description = "Наушники", contact = "demo" });
        var approve = responsible.PostAsync("/api/claims/1/approve", null);
        await Task.WhenAll(submit, approve);
        using var submitted = await submit;
        using var approved = await approve;
        Assert.Equal(HttpStatusCode.OK, approved.StatusCode);
        Assert.True(submitted.StatusCode is HttpStatusCode.Created or HttpStatusCode.Conflict);

        var claims = await responsible.GetFromJsonAsync<List<JsonElement>>("/api/items/1/claims");
        var winner = Assert.Single(claims!, c => c.GetProperty("status").GetString() == "Approved");
        Assert.Equal("user1", winner.GetProperty("owner").GetString());
        var created = submitted.StatusCode == HttpStatusCode.Created;
        Assert.Equal(created ? 2 : 1, claims!.Count);
        if (created)
        {
            var other = Assert.Single(claims, c => c.GetProperty("owner").GetString() == "user2");
            Assert.Equal("Rejected", other.GetProperty("status").GetString());
        }
        var item = await responsible.GetFromJsonAsync<JsonElement>("/api/items/1");
        Assert.Equal("Issued", item.GetProperty("status").GetString());
        Assert.Equal("user1", item.GetProperty("issuedTo").GetString());
    }
}
