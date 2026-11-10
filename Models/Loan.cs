namespace Library.Models;

// Represents a single book loan record.
public class Loan
{
    public int Id { get; set; }
    public string Isbn { get; set; } = "";
    public int CardNumber { get; set; }
    public DateTime IssuedAt { get; set; }
    public DateTime DueAt { get; set; }
    public DateTime? ReturnedAt { get; set; }

    public bool IsReturned => ReturnedAt.HasValue;

    // Calculates overdue days relative to the given date.
    public int GetOverdueDays(DateTime asOf)
    {
        DateTime endDate = (ReturnedAt ?? asOf).Date;
        int overdue = (endDate - DueAt.Date).Days;
        return overdue > 0 ? overdue : 0;
    }

    public override string ToString()
    {
        string status = ReturnedAt.HasValue
            ? $"Returned {ReturnedAt.Value:yyyy-MM-dd}"
            : $"Due {DueAt:yyyy-MM-dd}";
        return $"Loan #{Id}: ISBN {Isbn}, Card #{CardNumber}, Issued {IssuedAt:yyyy-MM-dd} ({status})";
    }
}
