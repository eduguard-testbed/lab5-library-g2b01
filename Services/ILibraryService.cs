using Library.Models;

namespace Library.Services;

// Defines core library management, search, statistics, and persistence operations.
public interface ILibraryService
{
    void AddBook(Book book);
    void UpdateBook(Book book);
    void RemoveBook(string isbn);

    void AddReader(Reader reader);
    void UpdateReader(Reader reader);
    void RemoveReader(int cardNumber);

    Loan IssueBook(string isbn, int cardNumber, DateTime now);
    decimal ReturnBook(int loanId, DateTime now);

    IReadOnlyList<Book> SearchBooks(string? text, int? year, string? genre, string sortBy);

    IReadOnlyList<Book> GetAllBooks();
    Book? GetBookByIsbn(string isbn);
    int GetAvailableCopies(string isbn);

    IReadOnlyList<Reader> GetAllReaders();
    Reader? GetReaderByCard(int cardNumber);

    IReadOnlyList<Loan> GetAllLoans();
    IReadOnlyList<Loan> GetActiveLoans();

    IReadOnlyList<PopularBookReport> GetTopPopularBooks(int count = 5);
    IReadOnlyList<OverdueReaderReport> GetOverdueReaders(DateTime now);
    double GetAverageLoanDurationDays();
    IReadOnlyList<MonthlyLoanReport> GetMonthlyLoans(int year);
    LibraryStatisticsSummary GetStatisticsSummary();

    Task LoadAsync(CancellationToken cancellationToken = default);
    Task SaveAsync(CancellationToken cancellationToken = default);
    void SeedSampleData();
}
