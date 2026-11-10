using Library.Models;

namespace Library.Storage;

// Defines persistence operations for library data.
public interface IRepository
{
    LibraryData Load();
    void Save(LibraryData data);

    Task<LibraryData> LoadAsync(CancellationToken cancellationToken = default);
    Task SaveAsync(LibraryData data, CancellationToken cancellationToken = default);
}

// Root container serialized to JSON.
public class LibraryData
{
    public List<Book> Books { get; set; } = new();
    public List<Reader> Readers { get; set; } = new();
    public List<Loan> Loans { get; set; } = new();
}
