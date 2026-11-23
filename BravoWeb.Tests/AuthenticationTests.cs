using System.Security.Claims;
using BravoWeb.Services;

namespace BravoWeb.Tests;

public class AuthenticationTests
{
    [Fact]
    public void HashPassword_VerifiesTheSamePasswordAndRejectsAnother()
    {
        using var db = new SqliteDb();
        var auth = new UserAuthenticationService(db.Context);
        var hash = auth.HashPassword("Admin@12345");

        Assert.True(auth.VerifyPassword("Admin@12345", hash));
        Assert.False(auth.VerifyPassword("wrong-password", hash));
        Assert.False(auth.VerifyPassword("Admin@12345", "not-base64"));
    }

    [Fact]
    public async Task CreateUser_ThenAuthenticate_UpdatesLastLogin()
    {
        using var db = new SqliteDb();
        var auth = new UserAuthenticationService(db.Context);

        var created = await auth.CreateUserAsync("admin", "admin@bravoweb.com", "Admin@12345", "Admin");
        Assert.True(created.Success);

        var user = await auth.AuthenticateAsync("Admin", "Admin@12345");

        Assert.NotNull(user);
        Assert.True(auth.IsAdmin(user));
        Assert.NotNull(user.LastLoginAt);
    }

    [Fact]
    public async Task CreateUser_RejectsAShortPasswordAndADuplicateEmail()
    {
        using var db = new SqliteDb();
        var auth = new UserAuthenticationService(db.Context);

        var shortPassword = await auth.CreateUserAsync("admin", "admin@bravoweb.com", "short", "Admin");
        Assert.False(shortPassword.Success);

        Assert.True((await auth.CreateUserAsync("admin", "admin@bravoweb.com", "Admin@12345", "Admin")).Success);
        var duplicate = await auth.CreateUserAsync("other", "ADMIN@bravoweb.com", "Admin@12345", "Editor");

        Assert.False(duplicate.Success);
        Assert.Contains("Email", duplicate.Message);
    }

    [Fact]
    public void GetUserId_ReadsTheNameIdentifier()
    {
        var principal = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "12")]));

        Assert.Equal(12, principal.GetUserId());
        Assert.Null(new ClaimsPrincipal().GetUserId());
    }
}
