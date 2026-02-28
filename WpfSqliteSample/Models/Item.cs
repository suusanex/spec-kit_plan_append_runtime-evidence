namespace WpfSqliteSample.Models;

public class Item
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string? Memo { get; set; }

    public DateTime CreatedAt { get; set; }
}