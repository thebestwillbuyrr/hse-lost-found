using LostFound.Api;
using Microsoft.AspNetCore.Identity;
using Xunit;

namespace LostFound.Tests;

public class PasswordTests
{
    private sealed class CountingHasher : PasswordHasher<Account>
    {
        public int Calls { get; private set; }

        public override PasswordVerificationResult VerifyHashedPassword(
            Account user, string hashedPassword, string providedPassword)
        {
            Calls++;
            return base.VerifyHashedPassword(user, hashedPassword, providedPassword);
        }
    }

    [Fact]
    public void Unknown_Login_And_Wrong_Password_Each_Verify_One_Hash()
    {
        var hasher = new CountingHasher();
        var store = new Store(hasher);
        store.AddAccount("known", Role.User, "demo");
        Assert.Null(store.CheckPassword("unknown", "wrong"));
        Assert.Equal(1, hasher.Calls);
        Assert.Null(store.CheckPassword("known", "wrong"));
        Assert.Equal(2, hasher.Calls);
    }
}
