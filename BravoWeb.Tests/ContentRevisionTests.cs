using System.Security.Claims;
using BravoWeb.Models;
using BravoWeb.Services;
using Microsoft.EntityFrameworkCore;

namespace BravoWeb.Tests;

public class ContentRevisionTests
{
    [Fact]
    public void Place_UsesHomeForAMissingPage()
    {
        var place = ContentRevisionWriter.Place(null);

        Assert.Equal("Trang chủ", place.Title);
        Assert.Equal("/", place.Slug);
    }

    [Fact]
    public void Place_PrefixesTheSlug()
    {
        var place = ContentRevisionWriter.Place(new SitePage { Title = "Giới thiệu", Slug = "gioi-thieu" });

        Assert.Equal("Giới thiệu", place.Title);
        Assert.Equal("/gioi-thieu", place.Slug);
    }

    [Fact]
    public void AddChange_SkipsIdenticalValuesAndTruncatesLongText()
    {
        var changes = new List<FieldChange>();
        ContentRevisionWriter.AddChange(changes, "Tiêu đề", "A", "A");
        ContentRevisionWriter.AddChange(changes, "HTML", null, new string('x', 4001));

        var change = Assert.Single(changes);
        Assert.Equal("HTML", change.Field);
        Assert.Equal("", change.Before);
        Assert.Equal(4001, change.After.Length);
        Assert.EndsWith("…", change.After);
    }

    [Fact]
    public void AddDataChanges_ListsOnlyKeysThatDiffer()
    {
        var changes = new List<FieldChange>();
        ContentRevisionWriter.AddDataChanges(
            changes,
            """{"TITLE":"Cũ","CTA_HREF":"#"}""",
            """{"TITLE":"Mới","CTA_HREF":"#"}""");

        var change = Assert.Single(changes);
        Assert.Equal("TITLE", change.Field);
        Assert.Equal("Cũ", change.Before);
        Assert.Equal("Mới", change.After);
    }

    [Fact]
    public void ReadChanges_RoundTripsCamelCaseJson()
    {
        var changes = new List<FieldChange>();
        ContentRevisionWriter.AddChange(changes, "Slug", "cu", "moi");
        using var db = new SqliteDb();
        var writer = new ContentRevisionWriter(db.Context);
        writer.Add(Admin(), "Sửa", "Giới thiệu", "/gioi-thieu", 3, 9, "Mở đầu", changes);
        db.Context.SaveChanges();

        var stored = db.Context.ContentRevisions.AsNoTracking().Single();
        var read = ContentRevisionWriter.ReadChanges(stored.ChangesJson);

        Assert.Equal("Sửa", stored.Action);
        Assert.Equal("admin", stored.ActorName);
        Assert.Equal(7, stored.UserId);
        Assert.Equal(3, stored.PageId);
        Assert.Equal(9, stored.FragmentId);
        var field = Assert.Single(read);
        Assert.Equal("Slug", field.Field);
        Assert.Equal("cu", field.Before);
        Assert.Equal("moi", field.After);
    }

    [Fact]
    public void Add_DoesNotStoreAnEmptyRevision()
    {
        using var db = new SqliteDb();
        var writer = new ContentRevisionWriter(db.Context);

        writer.Add(Admin(), "Sửa", "Trang chủ", "/", null, 1, "Block", new List<FieldChange>());
        db.Context.SaveChanges();

        Assert.Empty(db.Context.ContentRevisions);
    }

    [Fact]
    public void ReadChanges_ReturnsEmptyForBrokenJson()
    {
        Assert.Empty(ContentRevisionWriter.ReadChanges("{"));
        Assert.Empty(ContentRevisionWriter.ReadChanges(null));
    }

    [Fact]
    public void FormatWhen_ShowsVietnamTime()
    {
        var utc = new DateTime(2026, 11, 23, 4, 0, 0, DateTimeKind.Utc);

        Assert.Equal("23/11/2026 11:00 ICT", ContentRevisionWriter.FormatWhen(utc));
    }

    private static ClaimsPrincipal Admin()
    {
        var identity = new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, "7"),
            new Claim(ClaimTypes.Name, "admin")
        ], "test");
        return new ClaimsPrincipal(identity);
    }
}
