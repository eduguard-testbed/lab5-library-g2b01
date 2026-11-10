using System.Globalization;
using Library.Models;
using Library.Storage;

namespace Library.Services;

// Implements library business logic, validation, search, and statistics.
public class LibraryService : ILibraryService
{
    public const int MaxActiveLoansPerReader = 3;
    public const int LoanDurationDays = 14;
    public const decimal FinePerOverdueDay = 5m;

    private readonly IRepository _repository;
    private LibraryData _data = new();

    public LibraryService(IRepository repository)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
    }

    public async Task LoadAsync(CancellationToken cancellationToken = default) =>
        _data = await _repository.LoadAsync(cancellationToken);

    public async Task SaveAsync(CancellationToken cancellationToken = default) =>
        await _repository.SaveAsync(_data, cancellationToken);

    public void AddBook(Book book)
    {
        ValidateBook(book);
        if (_data.Books.Any(b => b.Isbn.Equals(book.Isbn.Trim(), StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException($"A book with ISBN '{book.Isbn}' already exists.");

        _data.Books.Add(new Book
        {
            Isbn = book.Isbn.Trim(),
            Title = book.Title.Trim(),
            Author = book.Author.Trim(),
            Year = book.Year,
            Genre = book.Genre.Trim(),
            Copies = book.Copies
        });
    }

    public void UpdateBook(Book book)
    {
        ValidateBook(book);
        Book existing = FindBookOrThrow(book.Isbn);
        int issuedCount = CountActiveLoansForBook(existing.Isbn);
        if (book.Copies < issuedCount)
            throw new InvalidOperationException($"Cannot set copies to {book.Copies} because {issuedCount} copies are currently issued.");

        existing.Title = book.Title.Trim();
        existing.Author = book.Author.Trim();
        existing.Year = book.Year;
        existing.Genre = book.Genre.Trim();
        existing.Copies = book.Copies;
    }

    public void RemoveBook(string isbn)
    {
        Book existing = FindBookOrThrow(isbn);
        if (CountActiveLoansForBook(existing.Isbn) > 0)
            throw new InvalidOperationException("Cannot delete a book that is currently issued to a reader.");

        _data.Books.Remove(existing);
    }

    public void AddReader(Reader reader)
    {
        ValidateReader(reader);
        if (_data.Readers.Any(r => r.CardNumber == reader.CardNumber))
            throw new InvalidOperationException($"A reader with card #{reader.CardNumber} already exists.");

        _data.Readers.Add(new Reader
        {
            CardNumber = reader.CardNumber,
            FullName = reader.FullName.Trim(),
            Phone = reader.Phone.Trim(),
            RegisteredAt = reader.RegisteredAt == default ? DateTime.Today : reader.RegisteredAt
        });
    }

    public void UpdateReader(Reader reader)
    {
        ValidateReader(reader);
        Reader existing = FindReaderOrThrow(reader.CardNumber);
        existing.FullName = reader.FullName.Trim();
        existing.Phone = reader.Phone.Trim();
        if (reader.RegisteredAt != default)
            existing.RegisteredAt = reader.RegisteredAt;
    }

    public void RemoveReader(int cardNumber)
    {
        Reader existing = FindReaderOrThrow(cardNumber);
        if (_data.Loans.Any(l => l.CardNumber == cardNumber && !l.IsReturned))
            throw new InvalidOperationException("Cannot delete a reader who has unreturned books.");

        _data.Readers.Remove(existing);
    }

    public Loan IssueBook(string isbn, int cardNumber, DateTime now)
    {
        Book book = FindBookOrThrow(isbn);
        Reader reader = FindReaderOrThrow(cardNumber);

        if (book.Copies - CountActiveLoansForBook(book.Isbn) <= 0)
            throw new InvalidOperationException($"No available copies of '{book.Title}' right now.");

        int activeForReader = _data.Loans.Count(l => l.CardNumber == reader.CardNumber && !l.IsReturned);
        if (activeForReader >= MaxActiveLoansPerReader)
            throw new InvalidOperationException($"Reader #{reader.CardNumber} already has {MaxActiveLoansPerReader} active loans.");

        int nextId = _data.Loans.Count == 0 ? 1 : _data.Loans.Max(l => l.Id) + 1;
        var loan = new Loan
        {
            Id = nextId,
            Isbn = book.Isbn,
            CardNumber = reader.CardNumber,
            IssuedAt = now,
            DueAt = now.AddDays(LoanDurationDays),
            ReturnedAt = null
        };
        _data.Loans.Add(loan);
        return loan;
    }

    public decimal ReturnBook(int loanId, DateTime now)
    {
        Loan loan = _data.Loans.FirstOrDefault(l => l.Id == loanId)
            ?? throw new KeyNotFoundException($"Loan #{loanId} was not found.");
        if (loan.IsReturned)
            throw new InvalidOperationException($"Loan #{loanId} has already been returned.");

        loan.ReturnedAt = now;
        return loan.GetOverdueDays(now) * FinePerOverdueDay;
    }

    public IReadOnlyList<Book> SearchBooks(string? text, int? year, string? genre, string sortBy)
    {
        IEnumerable<Book> query = _data.Books;

        if (!string.IsNullOrWhiteSpace(text))
        {
            string term = text.Trim();
            query = query.Where(b =>
                b.Title.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                b.Author.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        if (year.HasValue)
            query = query.Where(b => b.Year == year.Value);

        if (!string.IsNullOrWhiteSpace(genre))
        {
            string genreTerm = genre.Trim();
            query = query.Where(b => b.Genre.Contains(genreTerm, StringComparison.OrdinalIgnoreCase));
        }

        string sortKey = sortBy?.Trim().ToLowerInvariant() ?? "title";
        query = sortKey switch
        {
            "author" => query.OrderBy(b => b.Author, StringComparer.OrdinalIgnoreCase).ThenBy(b => b.Title, StringComparer.OrdinalIgnoreCase),
            "year" => query.OrderBy(b => b.Year).ThenBy(b => b.Title, StringComparer.OrdinalIgnoreCase),
            _ => query.OrderBy(b => b.Title, StringComparer.OrdinalIgnoreCase)
        };

        return query.ToList();
    }

    public IReadOnlyList<Book> GetAllBooks() =>
        _data.Books.OrderBy(b => b.Title, StringComparer.OrdinalIgnoreCase).ToList();

    public Book? GetBookByIsbn(string isbn) =>
        string.IsNullOrWhiteSpace(isbn)
            ? null
            : _data.Books.FirstOrDefault(b => b.Isbn.Equals(isbn.Trim(), StringComparison.OrdinalIgnoreCase));

    public int GetAvailableCopies(string isbn)
    {
        Book? book = GetBookByIsbn(isbn);
        return book is null ? 0 : Math.Max(0, book.Copies - CountActiveLoansForBook(book.Isbn));
    }

    public IReadOnlyList<Reader> GetAllReaders() =>
        _data.Readers.OrderBy(r => r.CardNumber).ToList();

    public Reader? GetReaderByCard(int cardNumber) =>
        _data.Readers.FirstOrDefault(r => r.CardNumber == cardNumber);

    public IReadOnlyList<Loan> GetAllLoans() =>
        _data.Loans.OrderByDescending(l => l.IssuedAt).ThenByDescending(l => l.Id).ToList();

    public IReadOnlyList<Loan> GetActiveLoans() =>
        _data.Loans.Where(l => !l.IsReturned).OrderBy(l => l.DueAt).ToList();

    public IReadOnlyList<PopularBookReport> GetTopPopularBooks(int count = 5)
    {
        if (count <= 0) return Array.Empty<PopularBookReport>();

        return _data.Loans
            .GroupBy(l => l.Isbn, StringComparer.OrdinalIgnoreCase)
            .Select(group =>
            {
                Book? book = GetBookByIsbn(group.Key);
                return new PopularBookReport(group.Key, book?.Title ?? "(Deleted book)", book?.Author ?? "Unknown", group.Count());
            })
            .OrderByDescending(r => r.LoanCount)
            .ThenBy(r => r.Title, StringComparer.OrdinalIgnoreCase)
            .Take(count)
            .ToList();
    }

    public IReadOnlyList<OverdueReaderReport> GetOverdueReaders(DateTime now)
    {
        return _data.Loans
            .Where(l => !l.IsReturned && l.GetOverdueDays(now) > 0)
            .GroupBy(l => l.CardNumber)
            .Select(group =>
            {
                Reader? reader = GetReaderByCard(group.Key);
                decimal totalFine = group.Sum(l => l.GetOverdueDays(now) * FinePerOverdueDay);
                return new OverdueReaderReport(group.Key, reader?.FullName ?? "(Unknown reader)", group.Count(), totalFine);
            })
            .OrderByDescending(r => r.TotalFine)
            .ThenBy(r => r.CardNumber)
            .ToList();
    }

    public double GetAverageLoanDurationDays()
    {
        List<Loan> returned = _data.Loans.Where(l => l.ReturnedAt.HasValue).ToList();
        return returned.Count == 0
            ? 0.0
            : returned.Average(l => Math.Max(0.0, (l.ReturnedAt!.Value - l.IssuedAt).TotalDays));
    }

    public IReadOnlyList<MonthlyLoanReport> GetMonthlyLoans(int year)
    {
        var countsByMonth = _data.Loans
            .Where(l => l.IssuedAt.Year == year)
            .GroupBy(l => l.IssuedAt.Month)
            .ToDictionary(g => g.Key, g => g.Count());

        var result = new List<MonthlyLoanReport>(12);
        for (int month = 1; month <= 12; month++)
        {
            string monthName = CultureInfo.InvariantCulture.DateTimeFormat.GetMonthName(month);
            countsByMonth.TryGetValue(month, out int count);
            result.Add(new MonthlyLoanReport(month, monthName, count));
        }

        return result;
    }

    public LibraryStatisticsSummary GetStatisticsSummary() =>
        new(_data.Books.Count, _data.Books.Sum(b => b.Copies), _data.Readers.Count,
            _data.Loans.Count(l => !l.IsReturned), Math.Round(GetAverageLoanDurationDays(), 2));

    public void SeedSampleData()
    {
        if (_data.Books.Count > 0 || _data.Readers.Count > 0 || _data.Loans.Count > 0)
            return;

        // Fictional sample books and readers for initial demonstration.
        _data.Books.AddRange(new[]
        {
            new Book { Isbn = "978-0-00-000001-1", Title = "Algorithms in Practice", Author = "Alex Mercer", Year = 2021, Genre = "Computer Science", Copies = 4 },
            new Book { Isbn = "978-0-00-000002-2", Title = "Clean Architecture Notes", Author = "Elena Vance", Year = 2020, Genre = "Software Engineering", Copies = 3 },
            new Book { Isbn = "978-0-00-000003-3", Title = "Winter Over the Steppe", Author = "Marta Savchuk", Year = 2018, Genre = "Fiction", Copies = 2 },
            new Book { Isbn = "978-0-00-000004-4", Title = "Database Internals Guide", Author = "Victor Krol", Year = 2022, Genre = "Computer Science", Copies = 3 },
            new Book { Isbn = "978-0-00-000005-5", Title = "The Glass Observatory", Author = "Nadia Hrytsak", Year = 2019, Genre = "Sci-Fi", Copies = 2 },
            new Book { Isbn = "978-0-00-000006-6", Title = "Linear Algebra Basics", Author = "Dmytro Orlov", Year = 2017, Genre = "Mathematics", Copies = 5 }
        });

        _data.Readers.AddRange(new[]
        {
            new Reader { CardNumber = 1001, FullName = "Olena Kovalenko", Phone = "+380001112233", RegisteredAt = new DateTime(2025, 9, 1) },
            new Reader { CardNumber = 1002, FullName = "Taras Bondar", Phone = "+380002223344", RegisteredAt = new DateTime(2025, 10, 12) },
            new Reader { CardNumber = 1003, FullName = "Iryna Melnyk", Phone = "+380003334455", RegisteredAt = new DateTime(2026, 1, 15) }
        });

        DateTime today = DateTime.Today;
        _data.Loans.AddRange(new[]
        {
            new Loan { Id = 1, Isbn = "978-0-00-000001-1", CardNumber = 1001, IssuedAt = today.AddDays(-30), DueAt = today.AddDays(-16), ReturnedAt = today.AddDays(-20) },
            new Loan { Id = 2, Isbn = "978-0-00-000002-2", CardNumber = 1001, IssuedAt = today.AddDays(-25), DueAt = today.AddDays(-11), ReturnedAt = today.AddDays(-10) },
            new Loan { Id = 3, Isbn = "978-0-00-000001-1", CardNumber = 1002, IssuedAt = today.AddDays(-20), DueAt = today.AddDays(-6), ReturnedAt = null },
            new Loan { Id = 4, Isbn = "978-0-00-000003-3", CardNumber = 1003, IssuedAt = today.AddDays(-5), DueAt = today.AddDays(9), ReturnedAt = null },
            new Loan { Id = 5, Isbn = "978-0-00-000004-4", CardNumber = 1002, IssuedAt = today.AddDays(-40), DueAt = today.AddDays(-26), ReturnedAt = today.AddDays(-30) }
        });
    }

    private Book FindBookOrThrow(string isbn)
    {
        if (string.IsNullOrWhiteSpace(isbn))
            throw new ArgumentException("ISBN cannot be empty.", nameof(isbn));
        return GetBookByIsbn(isbn) ?? throw new KeyNotFoundException($"Book with ISBN '{isbn}' was not found.");
    }

    private Reader FindReaderOrThrow(int cardNumber) =>
        GetReaderByCard(cardNumber) ?? throw new KeyNotFoundException($"Reader with card #{cardNumber} was not found.");

    private int CountActiveLoansForBook(string isbn) =>
        _data.Loans.Count(l => l.Isbn.Equals(isbn, StringComparison.OrdinalIgnoreCase) && !l.IsReturned);

    private static void ValidateBook(Book book)
    {
        ArgumentNullException.ThrowIfNull(book);
        if (string.IsNullOrWhiteSpace(book.Isbn)) throw new ArgumentException("ISBN is required.");
        if (string.IsNullOrWhiteSpace(book.Title)) throw new ArgumentException("Book title is required.");
        if (string.IsNullOrWhiteSpace(book.Author)) throw new ArgumentException("Book author is required.");
        if (string.IsNullOrWhiteSpace(book.Genre)) throw new ArgumentException("Book genre is required.");

        int maxYear = DateTime.Now.Year + 1;
        if (book.Year < 1450 || book.Year > maxYear)
            throw new ArgumentException($"Publication year must be between 1450 and {maxYear}.");
        if (book.Copies < 0)
            throw new ArgumentException("Number of copies cannot be negative.");
    }

    private static void ValidateReader(Reader reader)
    {
        ArgumentNullException.ThrowIfNull(reader);
        if (reader.CardNumber <= 0) throw new ArgumentException("Card number must be a positive integer.");
        if (string.IsNullOrWhiteSpace(reader.FullName)) throw new ArgumentException("Reader full name is required.");
        if (string.IsNullOrWhiteSpace(reader.Phone)) throw new ArgumentException("Reader phone number is required.");
    }
}
