namespace Infrastructure.Persistence;

public sealed class BookRow
{
    public string Id { get; set; } = "";
    public string Isbn { get; set; } = "";
    public string Title { get; set; } = "";
    public int Year { get; set; }
    
    // Навігаційна властивість для зв'язку 1:N
    public List<CopyRow> Copies { get; set; } = [];
}

public sealed class CopyRow
{
    public int Id { get; set; }
    public string BookId { get; set; } = "";
    public bool IsIssued { get; set; }
    
    // Навігаційна властивість
    public BookRow Book { get; set; } = null!;
}