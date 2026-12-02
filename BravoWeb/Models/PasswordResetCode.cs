using System.ComponentModel.DataAnnotations;

namespace BravoWeb.Models;

/// <summary>
/// One-time code for a password change. The code and any pending password are stored as hashes.
/// ActorUserId is empty when the account owner requested the reset, and set when an admin reset an editor.
/// </summary>
public class PasswordResetCode
{
    public int Id { get; set; }

    public int UserId { get; set; }

    public int? ActorUserId { get; set; }

    [Required]
    public string CodeSalt { get; set; } = "";

    [Required]
    public string CodeHash { get; set; } = "";

    public string? PendingPasswordHash { get; set; }

    public DateTime ExpiresAt { get; set; }

    public int FailedAttempts { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
