namespace BravoWeb.Models;

public class BlockBoardGroup
{
    public int? PageId { get; init; }

    public string Title { get; init; } = "";

    public string Path { get; init; } = "/";

    public List<ContentFragment> Fragments { get; init; } = new();
}
