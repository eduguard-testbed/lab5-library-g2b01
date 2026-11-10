namespace Library.Models;

// Record models used for library statistics and reports.

public record PopularBookReport(
    string Isbn,
    string Title,
    string Author,
    int LoanCount
);

public record OverdueReaderReport(
    int CardNumber,
    string FullName,
    int OverdueBooksCount,
    decimal TotalFine
);

public record MonthlyLoanReport(
    int Month,
    string MonthName,
    int LoanCount
);

public record LibraryStatisticsSummary(
    int TotalBooks,
    int TotalCopies,
    int TotalReaders,
    int ActiveLoans,
    double AverageLoanDurationDays
);
