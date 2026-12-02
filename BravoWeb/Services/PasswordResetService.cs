using System.Security.Cryptography;
using System.Text;
using BravoWeb.Data;
using BravoWeb.Models;
using Microsoft.EntityFrameworkCore;

namespace BravoWeb.Services;

public class PasswordResetService
{
    public const string GenericSent = "If the email exists, a code was sent";
    public const string SentToActor = "A code was sent to your email";
    public const string SmtpMissing = "SMTP is not configured";
    public const string SendFailed = "Could not send email";
    public const string CodeInvalid = "Code is invalid";
    public const string CodeExpired = "Code has expired";
    public const string AdminOnly = "Only an admin can reset another account";
    public const string AdminTargetBlocked = "An admin password can only be reset from that admin's own email";

    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(10);
    private readonly AppDbContext _db;
    private readonly UserAuthenticationService _auth;
    private readonly IMailSender _mail;
    private readonly TimeProvider _clock;

    public PasswordResetService(AppDbContext db, UserAuthenticationService auth, IMailSender mail, TimeProvider clock)
    {
        _db = db;
        _auth = auth;
        _mail = mail;
        _clock = clock;
    }

    public async Task<(bool Ok, bool MailFailed, string Message)> RequestSelfAsync(string email)
    {
        var user = await FindActiveByEmail(email);
        if (user == null)
            return (true, false, GenericSent);

        var code = await StoreCode(user.Id, actorId: null, pendingPasswordHash: null);
        var sent = await TrySend(user.Email, "Mã đặt lại mật khẩu Atria", SelfBody(code));
        if (!sent.Ok)
        {
            await DeleteOpenCodes(user.Id, actorId: null);
            return (false, true, sent.Message);
        }

        return (true, false, GenericSent);
    }

    public async Task<(bool Success, string Message)> ConfirmSelfAsync(string email, string code, string newPassword)
    {
        if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 8)
            return (false, "New password must be at least 8 characters");

        var user = await FindActiveByEmail(email);
        if (user == null)
            return (false, CodeInvalid);

        var row = await LatestCode(user.Id, actorId: null);
        var check = await CheckCode(row, code);
        if (!check.Success)
            return check;

        var updated = await _auth.ReplacePasswordAsync(user.Id, newPassword);
        if (!updated.Success)
            return updated;

        await DeleteOpenCodes(user.Id, actorId: null);
        return (true, "Password updated successfully");
    }

    public async Task<(bool Ok, bool MailFailed, string Message)> RequestAdminResetAsync(int actorId, int targetId, string newPassword)
    {
        if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 8)
            return (false, false, "New password must be at least 8 characters");

        var actor = await _db.Users.FirstOrDefaultAsync(u => u.Id == actorId && u.IsActive);
        if (actor == null || !UserAuthenticationService.IsAdminRole(actor.Role))
            return (false, false, AdminOnly);

        var target = await _db.Users.FirstOrDefaultAsync(u => u.Id == targetId);
        if (target == null)
            return (false, false, "User not found");
        if (!target.IsActive)
            return (false, false, "Account is inactive");
        if (target.Id == actor.Id || UserAuthenticationService.IsAdminRole(target.Role))
            return (false, false, AdminTargetBlocked);

        var pending = _auth.HashPassword(newPassword);
        var code = await StoreCode(target.Id, actor.Id, pending);
        var sent = await TrySend(actor.Email, "Mã xác nhận đặt lại mật khẩu Atria", AdminBody(target.Username, code));
        if (!sent.Ok)
        {
            await DeleteOpenCodes(target.Id, actor.Id);
            return (false, true, sent.Message);
        }

        return (true, false, SentToActor);
    }

    public async Task<(bool Success, string Message)> ConfirmAdminResetAsync(int actorId, int targetId, string code)
    {
        var actor = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == actorId && u.IsActive);
        if (actor == null || !UserAuthenticationService.IsAdminRole(actor.Role))
            return (false, AdminOnly);

        var target = await _db.Users.FirstOrDefaultAsync(u => u.Id == targetId);
        if (target == null)
            return (false, "User not found");
        if (target.Id == actor.Id || UserAuthenticationService.IsAdminRole(target.Role))
            return (false, AdminTargetBlocked);

        var row = await LatestCode(target.Id, actor.Id);
        var check = await CheckCode(row, code);
        if (!check.Success)
            return check;
        if (string.IsNullOrEmpty(row!.PendingPasswordHash))
            return (false, CodeInvalid);

        target.PasswordHash = row.PendingPasswordHash;
        await DeleteOpenCodes(target.Id, actor.Id);
        return (true, "Password updated successfully");
    }

    private async Task<User?> FindActiveByEmail(string email)
    {
        var normal = (email ?? "").Trim().ToLowerInvariant();
        if (normal.Length == 0)
            return null;
        return await _db.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == normal && u.IsActive);
    }

    private async Task<string> StoreCode(int userId, int? actorId, string? pendingPasswordHash)
    {
        await DeleteOpenCodes(userId, actorId);
        var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
        var salt = RandomNumberGenerator.GetBytes(16);
        _db.PasswordResetCodes.Add(new PasswordResetCode
        {
            UserId = userId,
            ActorUserId = actorId,
            CodeSalt = Convert.ToBase64String(salt),
            CodeHash = Convert.ToBase64String(SHA256.HashData(Combine(salt, Encoding.UTF8.GetBytes(code)))),
            PendingPasswordHash = pendingPasswordHash,
            ExpiresAt = _clock.GetUtcNow().UtcDateTime.Add(Lifetime),
            CreatedAt = _clock.GetUtcNow().UtcDateTime
        });
        await _db.SaveChangesAsync();
        return code;
    }

    private async Task DeleteOpenCodes(int userId, int? actorId)
    {
        var rows = await _db.PasswordResetCodes
            .Where(c => c.UserId == userId && c.ActorUserId == actorId)
            .ToListAsync();
        if (rows.Count == 0)
            return;
        _db.PasswordResetCodes.RemoveRange(rows);
        await _db.SaveChangesAsync();
    }

    private async Task<PasswordResetCode?> LatestCode(int userId, int? actorId)
    {
        return await _db.PasswordResetCodes
            .Where(c => c.UserId == userId && c.ActorUserId == actorId)
            .OrderByDescending(c => c.Id)
            .FirstOrDefaultAsync();
    }

    private async Task<(bool Success, string Message)> CheckCode(PasswordResetCode? row, string code)
    {
        if (row == null || string.IsNullOrWhiteSpace(code))
            return (false, CodeInvalid);

        if (row.ExpiresAt <= _clock.GetUtcNow().UtcDateTime)
        {
            _db.PasswordResetCodes.Remove(row);
            await _db.SaveChangesAsync();
            return (false, CodeExpired);
        }

        if (!CodeMatches(row, code.Trim()))
        {
            row.FailedAttempts++;
            if (row.FailedAttempts >= 5)
                _db.PasswordResetCodes.Remove(row);
            await _db.SaveChangesAsync();
            return (false, CodeInvalid);
        }

        return (true, "");
    }

    private static bool CodeMatches(PasswordResetCode row, string code)
    {
        try
        {
            var salt = Convert.FromBase64String(row.CodeSalt);
            var expected = Convert.FromBase64String(row.CodeHash);
            var actual = SHA256.HashData(Combine(salt, Encoding.UTF8.GetBytes(code)));
            return CryptographicOperations.FixedTimeEquals(actual, expected);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private async Task<(bool Ok, string Message)> TrySend(string to, string subject, string text)
    {
        try
        {
            await _mail.SendAsync(to, subject, text);
            return (true, "");
        }
        catch (InvalidOperationException ex) when (ex.Message == SmtpMissing)
        {
            return (false, SmtpMissing);
        }
        catch (Exception)
        {
            return (false, SendFailed);
        }
    }

    private static string SelfBody(string code) =>
        $"Mã đặt lại mật khẩu Atria của bạn là {code}. Mã hết hạn sau 10 phút.";

    private static string AdminBody(string username, string code) =>
        $"Mã xác nhận đặt lại mật khẩu cho tài khoản {username} là {code}. Mã hết hạn sau 10 phút.";

    private static byte[] Combine(byte[] left, byte[] right)
    {
        var buffer = new byte[left.Length + right.Length];
        Buffer.BlockCopy(left, 0, buffer, 0, left.Length);
        Buffer.BlockCopy(right, 0, buffer, left.Length, right.Length);
        return buffer;
    }
}
