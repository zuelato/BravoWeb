using System.Text.RegularExpressions;
using BravoWeb.Services;
using Microsoft.EntityFrameworkCore;

namespace BravoWeb.Tests;

public class AccountSecurityTests
{
    [Theory]
    [InlineData("Admin", "Admin", true)]
    [InlineData("editor", "Editor", false)]
    [InlineData("EDITOR", "Editor", false)]
    public async Task CreateUser_StoresOnlyAdminOrEditor(string role, string stored, bool admin)
    {
        using var db = new SqliteDb();
        var auth = new UserAuthenticationService(db.Context);

        var created = await auth.CreateUserAsync("person", "person@bravoweb.test", "Editor@12345", role);

        Assert.True(created.Success);
        Assert.Equal(stored, created.User!.Role);
        Assert.Equal(admin, auth.IsAdmin(created.User));
        Assert.NotEqual("Editor@12345", created.User.PasswordHash);
    }

    [Fact]
    public async Task CreateUser_RejectsAnUnknownRole()
    {
        using var db = new SqliteDb();
        var auth = new UserAuthenticationService(db.Context);

        var created = await auth.CreateUserAsync("person", "person@bravoweb.test", "Editor@12345", "Owner");

        Assert.False(created.Success);
        Assert.Equal("Role is invalid", created.Message);
    }

    [Fact]
    public async Task ListAccounts_DoesNotIncludeAPassword()
    {
        using var db = new SqliteDb();
        var auth = new UserAuthenticationService(db.Context);
        await auth.CreateUserAsync("editor", "editor@bravoweb.test", "Editor@12345", "Editor");

        var accounts = await auth.ListAccountsAsync();
        var account = Assert.Single(accounts);

        Assert.Equal("editor", account.Username);
        Assert.Equal("editor@bravoweb.test", account.Email);
        Assert.Equal("Editor", account.Role);
        Assert.DoesNotContain("Editor@12345", account.ToString());
    }

    [Fact]
    public async Task ForgotPassword_SendsASixDigitCodeAndResetsThePassword()
    {
        using var db = new SqliteDb();
        var auth = new UserAuthenticationService(db.Context);
        var mail = new CapturingMail();
        var resets = new PasswordResetService(db.Context, auth, mail, TimeProvider.System);
        await auth.CreateUserAsync("editor", "editor@bravoweb.test", "Editor@12345", "Editor");

        var requested = await resets.RequestSelfAsync("EDITOR@bravoweb.test");
        var code = Code(mail);

        Assert.True(requested.Ok);
        Assert.Equal("editor@bravoweb.test", mail.Sent[0].To);
        Assert.Equal(6, code.Length);

        var confirmed = await resets.ConfirmSelfAsync("editor@bravoweb.test", code, "Newpass@123");

        Assert.True(confirmed.Success);
        Assert.NotNull(await auth.AuthenticateAsync("editor", "Newpass@123"));
        Assert.False((await resets.ConfirmSelfAsync("editor@bravoweb.test", code, "Other@12345")).Success);
    }

    [Fact]
    public async Task ForgotPassword_DoesNotSendWhenTheEmailIsUnknown()
    {
        using var db = new SqliteDb();
        var mail = new CapturingMail();
        var resets = new PasswordResetService(db.Context, new UserAuthenticationService(db.Context), mail, TimeProvider.System);

        var requested = await resets.RequestSelfAsync("missing@bravoweb.test");

        Assert.True(requested.Ok);
        Assert.Empty(mail.Sent);
    }

    [Fact]
    public async Task ForgotPassword_RejectsAnExpiredCode()
    {
        using var db = new SqliteDb();
        var auth = new UserAuthenticationService(db.Context);
        var mail = new CapturingMail();
        var clock = new MutableClock { Now = new DateTimeOffset(2026, 12, 2, 8, 0, 0, TimeSpan.Zero) };
        var resets = new PasswordResetService(db.Context, auth, mail, clock);
        await auth.CreateUserAsync("editor", "editor@bravoweb.test", "Editor@12345", "Editor");
        await resets.RequestSelfAsync("editor@bravoweb.test");
        var code = Code(mail);

        clock.Now = clock.Now.AddMinutes(11);
        var confirmed = await resets.ConfirmSelfAsync("editor@bravoweb.test", code, "Newpass@123");

        Assert.False(confirmed.Success);
        Assert.Equal(PasswordResetService.CodeExpired, confirmed.Message);
        Assert.Null(await auth.AuthenticateAsync("editor", "Newpass@123"));
    }

    [Fact]
    public async Task AdminReset_SendsTheCodeToTheActingAdminAndHidesThePassword()
    {
        using var db = new SqliteDb();
        var auth = new UserAuthenticationService(db.Context);
        var mail = new CapturingMail();
        var resets = new PasswordResetService(db.Context, auth, mail, TimeProvider.System);
        var admin = (await auth.CreateUserAsync("admin", "admin@bravoweb.test", "Admin@12345", "Admin")).User!;
        var editor = (await auth.CreateUserAsync("editor", "editor@bravoweb.test", "Editor@12345", "Editor")).User!;

        var requested = await resets.RequestAdminResetAsync(admin.Id, editor.Id);
        var code = Code(mail);
        var pending = await db.Context.PasswordResetCodes.SingleAsync();

        Assert.True(requested.Ok);
        Assert.Equal("admin@bravoweb.test", mail.Sent[0].To);
        Assert.DoesNotContain("editor@bravoweb.test", mail.Sent[0].To);
        Assert.DoesNotContain("Fresh@12345", mail.Sent[0].Text);
        Assert.Null(pending.PendingPasswordHash);
        Assert.Null(await auth.AuthenticateAsync("editor", "Fresh@12345"));

        var confirmed = await resets.ConfirmAdminResetAsync(admin.Id, editor.Id, code);

        Assert.True(confirmed.Success);
        Assert.Null(await auth.AuthenticateAsync("editor", "Fresh@12345"));
        Assert.True(await resets.IsAdminResetVerified(admin.Id, editor.Id));

        var applied = await resets.ApplyAdminResetAsync(admin.Id, editor.Id, "Fresh@12345");

        Assert.True(applied.Success);
        Assert.NotNull(await auth.AuthenticateAsync("editor", "Fresh@12345"));
        Assert.Empty(await db.Context.PasswordResetCodes.ToListAsync());
    }

    [Fact]
    public async Task AdminReset_DoesNotChangeThePasswordBeforeTheCodeIsConfirmed()
    {
        using var db = new SqliteDb();
        var auth = new UserAuthenticationService(db.Context);
        var mail = new CapturingMail();
        var resets = new PasswordResetService(db.Context, auth, mail, TimeProvider.System);
        var admin = (await auth.CreateUserAsync("admin", "admin@bravoweb.test", "Admin@12345", "Admin")).User!;
        var editor = (await auth.CreateUserAsync("editor", "editor@bravoweb.test", "Editor@12345", "Editor")).User!;

        var applied = await resets.ApplyAdminResetAsync(admin.Id, editor.Id, "Fresh@12345");

        Assert.False(applied.Success);
        Assert.NotNull(await auth.AuthenticateAsync("editor", "Editor@12345"));

        await resets.RequestAdminResetAsync(admin.Id, editor.Id);
        await resets.CancelAdminResetAsync(admin.Id, editor.Id);

        Assert.Empty(await db.Context.PasswordResetCodes.ToListAsync());
        Assert.False((await resets.ConfirmAdminResetAsync(admin.Id, editor.Id, Code(mail))).Success);
    }

    [Fact]
    public async Task AdminReset_RefusesAnotherAdmin()
    {
        using var db = new SqliteDb();
        var auth = new UserAuthenticationService(db.Context);
        var mail = new CapturingMail();
        var resets = new PasswordResetService(db.Context, auth, mail, TimeProvider.System);
        var actor = (await auth.CreateUserAsync("ada", "ada@bravoweb.test", "Admin@12345", "Admin")).User!;
        var other = (await auth.CreateUserAsync("bao", "bao@bravoweb.test", "Admin@12345", "admin")).User!;

        var requested = await resets.RequestAdminResetAsync(actor.Id, other.Id);

        Assert.False(requested.Ok);
        Assert.Equal(PasswordResetService.AdminTargetBlocked, requested.Message);
        Assert.Empty(mail.Sent);
        Assert.NotNull(await auth.AuthenticateAsync("bao", "Admin@12345"));
    }

    [Fact]
    public void IsAdmin_ReadsTheRoleClaim()
    {
        var admin = new System.Security.Claims.ClaimsPrincipal(
            new System.Security.Claims.ClaimsIdentity([new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.Role, "Admin")], "test"));
        var editor = new System.Security.Claims.ClaimsPrincipal(
            new System.Security.Claims.ClaimsIdentity([new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.Role, "Editor")], "test"));

        Assert.True(admin.IsAdmin());
        Assert.False(editor.IsAdmin());
    }

    private static string Code(CapturingMail mail)
    {
        var match = Regex.Match(mail.Sent[^1].Text, @"\b\d{6}\b");
        Assert.True(match.Success);
        return match.Value;
    }

    private sealed class CapturingMail : IMailSender
    {
        public List<(string To, string Subject, string Text)> Sent { get; } = new();

        public Task SendAsync(string to, string subject, string text)
        {
            Sent.Add((to, subject, text));
            return Task.CompletedTask;
        }
    }

    private sealed class MutableClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; }
        public override DateTimeOffset GetUtcNow() => Now;
    }
}
