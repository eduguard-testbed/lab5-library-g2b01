namespace Library.Models;

// Represents a book in the library catalog.
public class Book
{
    public string Isbn { get; set; } = "";
    public string Title { get; set; } = "";
    public string Author { get; set; } = "";
    public int Year { get; set; }
    public string Genre { get; set; } = "";
    public int Copies { get; set; }

    public override string ToString()
    {
        return $"[{Isbn}] \"{Title}\" by {Author} ({Year}, {Genre}) - Copies: {Copies}";
    }
}
