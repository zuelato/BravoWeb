using System.ComponentModel.DataAnnotations;

namespace BravoWeb.Models;

public class ContentRevision
{
    public int Id { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public int? UserId { get; set; }

    [StringLength(100)]
    public string ActorName { get; set; } = "";

    [StringLength(40)]
    public string Action { get; set; } = "";

    [StringLength(200)]
    public string PageTitle { get; set; } = "";

    [StringLength(120)]
    public string Slug { get; set; } = "/";

    public int? PageId { get; set; }

    public int? FragmentId { get; set; }

    [StringLength(120)]
    public string BlockName { get; set; } = "";

    public string ChangesJson { get; set; } = "[]";
}

public class FieldChange
{
    public string Field { get; set; } = "";
    public string Before { get; set; } = "";
    public string After { get; set; } = "";
}
