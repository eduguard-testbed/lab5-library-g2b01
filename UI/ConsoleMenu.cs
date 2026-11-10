using Library.Models;
using Library.Services;

namespace Library.UI;

// Handles console interaction, input validation, and menu navigation.
public class ConsoleMenu
{
    private readonly ILibraryService _service;

    public ConsoleMenu(ILibraryService service)
    {
        _service = service ?? throw new ArgumentNullException(nameof(service));
    }

    public async Task RunAsync()
    {
        while (true)
        {
            Console.WriteLine("\n=== БІБЛІОТЕКА ===");
            Console.WriteLine("1. Книги\n2. Читачі\n3. Видача й повернення\n4. Пошук книг\n5. Статистика\n0. Вихід");
            Console.Write("> ");

            switch (Console.ReadLine()?.Trim())
            {
                case "1": await HandleBooksMenuAsync(); break;
                case "2": await HandleReadersMenuAsync(); break;
                case "3": await HandleLoansMenuAsync(); break;
                case "4": HandleSearchMenu(); break;
                case "5": HandleStatisticsMenu(); break;
                case "0":
                    await _service.SaveAsync();
                    Console.WriteLine("Дані збережено. До побачення!");
                    return;
                default:
                    Console.WriteLine("Невідома команда. Введіть число від 0 до 5.");
                    break;
            }
        }
    }

    private async Task HandleBooksMenuAsync()
    {
        while (true)
        {
            Console.WriteLine("\n--- Книги ---");
            Console.WriteLine("1. Показати всі книги\n2. Додати книгу\n3. Редагувати книгу\n4. Видалити книгу\n0. Назад");
            Console.Write("> ");

            string? choice = Console.ReadLine()?.Trim();
            if (choice == "0") return;

            await ExecuteSafelyAsync(async () =>
            {
                switch (choice)
                {
                    case "1":
                        PrintBooks(_service.GetAllBooks());
                        break;
                    case "2":
                        _service.AddBook(ReadBookInput(null));
                        await _service.SaveAsync();
                        Console.WriteLine("Книгу успішно додано.");
                        break;
                    case "3":
                        string editIsbn = ReadNonEmptyString("Введіть ISBN книги для редагування: ");
                        if (_service.GetBookByIsbn(editIsbn) is null)
                        {
                            Console.WriteLine("Книгу з таким ISBN не знайдено.");
                            break;
                        }
                        _service.UpdateBook(ReadBookInput(editIsbn));
                        await _service.SaveAsync();
                        Console.WriteLine("Книгу оновлено.");
                        break;
                    case "4":
                        _service.RemoveBook(ReadNonEmptyString("Введіть ISBN книги для видалення: "));
                        await _service.SaveAsync();
                        Console.WriteLine("Книгу видалено.");
                        break;
                    default:
                        Console.WriteLine("Некоректний вибір. Спробуйте ще раз.");
                        break;
                }
            });
        }
    }

    private async Task HandleReadersMenuAsync()
    {
        while (true)
        {
            Console.WriteLine("\n--- Читачі ---");
            Console.WriteLine("1. Показати всіх читачів\n2. Додати читача\n3. Редагувати читача\n4. Видалити читача\n0. Назад");
            Console.Write("> ");

            string? choice = Console.ReadLine()?.Trim();
            if (choice == "0") return;

            await ExecuteSafelyAsync(async () =>
            {
                switch (choice)
                {
                    case "1":
                        PrintList(_service.GetAllReaders(), "Список читачів порожній.");
                        break;
                    case "2":
                        _service.AddReader(ReadReaderInput(null));
                        await _service.SaveAsync();
                        Console.WriteLine("Читача додано.");
                        break;
                    case "3":
                        int editCard = ReadPositiveInt("Введіть номер квитка для редагування: ");
                        Reader? existing = _service.GetReaderByCard(editCard);
                        if (existing is null)
                        {
                            Console.WriteLine("Читача з таким номером квитка не знайдено.");
                            break;
                        }
                        Reader updated = ReadReaderInput(editCard);
                        updated.RegisteredAt = existing.RegisteredAt;
                        _service.UpdateReader(updated);
                        await _service.SaveAsync();
                        Console.WriteLine("Дані читача оновлено.");
                        break;
                    case "4":
                        _service.RemoveReader(ReadPositiveInt("Введіть номер квитка для видалення: "));
                        await _service.SaveAsync();
                        Console.WriteLine("Читача видалено.");
                        break;
                    default:
                        Console.WriteLine("Некоректний вибір. Спробуйте ще раз.");
                        break;
                }
            });
        }
    }

    private async Task HandleLoansMenuAsync()
    {
        while (true)
        {
            Console.WriteLine("\n--- Видача й повернення ---");
            Console.WriteLine("1. Показати активні видачі\n2. Показати всі видачі\n3. Видати книгу\n4. Повернути книгу\n0. Назад");
            Console.Write("> ");

            string? choice = Console.ReadLine()?.Trim();
            if (choice == "0") return;

            await ExecuteSafelyAsync(async () =>
            {
                switch (choice)
                {
                    case "1":
                        PrintList(_service.GetActiveLoans(), "Активних видач немає.");
                        break;
                    case "2":
                        PrintList(_service.GetAllLoans(), "Записів про видачу немає.");
                        break;
                    case "3":
                        string isbn = ReadNonEmptyString("Введіть ISBN книги: ");
                        int cardNumber = ReadPositiveInt("Введіть номер квитка читача: ");
                        Loan loan = _service.IssueBook(isbn, cardNumber, DateTime.Now);
                        await _service.SaveAsync();
                        Console.WriteLine($"Книгу видано. ID видачі: {loan.Id}, повернути до: {loan.DueAt:yyyy-MM-dd}.");
                        break;
                    case "4":
                        int loanId = ReadPositiveInt("Введіть ID видачі: ");
                        decimal fine = _service.ReturnBook(loanId, DateTime.Now);
                        await _service.SaveAsync();
                        Console.WriteLine(fine > 0
                            ? $"Книгу повернуто з простроченням. Штраф: {fine:0.00} грн."
                            : "Книгу успішно повернуто без штрафу.");
                        break;
                    default:
                        Console.WriteLine("Некоректний вибір. Спробуйте ще раз.");
                        break;
                }
            });
        }
    }

    private void HandleSearchMenu()
    {
        Console.WriteLine("\n--- Пошук книг ---");
        Console.Write("Частина назви або автора (Enter - пропустити): ");
        string? text = Console.ReadLine();
        int? year = ReadOptionalInt("Рік видання (Enter - пропустити): ");
        Console.Write("Жанр (Enter - пропустити): ");
        string? genre = Console.ReadLine();
        Console.Write("Сортувати за (title / author / year, за замовчуванням title): ");
        string? sortBy = Console.ReadLine()?.Trim();

        IReadOnlyList<Book> results = _service.SearchBooks(text, year, genre, string.IsNullOrEmpty(sortBy) ? "title" : sortBy);
        Console.WriteLine($"Знайдено книг: {results.Count}");
        PrintBooks(results);
    }

    private void HandleStatisticsMenu()
    {
        Console.WriteLine("\n--- Статистика бібліотеки ---");
        LibraryStatisticsSummary summary = _service.GetStatisticsSummary();
        Console.WriteLine($"Усього найменувань книг: {summary.TotalBooks} (примірників: {summary.TotalCopies})");
        Console.WriteLine($"Зареєстровано читачів: {summary.TotalReaders}");
        Console.WriteLine($"Активних видач: {summary.ActiveLoans}");
        Console.WriteLine($"Середня тривалість видачі (повернуті): {summary.AverageLoanDurationDays:0.00} дн.");

        Console.WriteLine("\nТоп-5 найпопулярніших книг:");
        IReadOnlyList<PopularBookReport> topBooks = _service.GetTopPopularBooks(5);
        if (topBooks.Count == 0) Console.WriteLine("  Немає даних про видачі.");
        for (int i = 0; i < topBooks.Count; i++)
        {
            PopularBookReport item = topBooks[i];
            Console.WriteLine($"  {i + 1}. \"{item.Title}\" ({item.Author}) [{item.Isbn}] — видач: {item.LoanCount}");
        }

        Console.WriteLine("\nЧитачі з простроченими книгами:");
        IReadOnlyList<OverdueReaderReport> overdue = _service.GetOverdueReaders(DateTime.Now);
        if (overdue.Count == 0) Console.WriteLine("  Прострочених повернень немає.");
        foreach (OverdueReaderReport r in overdue)
        {
            Console.WriteLine($"  Квиток #{r.CardNumber} {r.FullName} — прострочено книг: {r.OverdueBooksCount}, штраф: {r.TotalFine:0.00} грн");
        }

        int year = ReadOptionalInt($"\nРік для помісячної статистики (Enter = {DateTime.Now.Year}): ") ?? DateTime.Now.Year;
        Console.WriteLine($"Кількість видач за {year} рік:");
        foreach (MonthlyLoanReport month in _service.GetMonthlyLoans(year))
        {
            Console.WriteLine($"  {month.Month:00} ({month.MonthName,-9}): {month.LoanCount}");
        }
    }

    private void PrintBooks(IReadOnlyList<Book> books)
    {
        if (books.Count == 0) { Console.WriteLine("Список книг порожній."); return; }
        foreach (Book book in books)
            Console.WriteLine($"{book} | Доступно: {_service.GetAvailableCopies(book.Isbn)}");
    }

    private static void PrintList<T>(IReadOnlyList<T> items, string emptyMessage)
    {
        if (items.Count == 0) { Console.WriteLine(emptyMessage); return; }
        foreach (T item in items) Console.WriteLine(item);
    }

    private static async Task ExecuteSafelyAsync(Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or KeyNotFoundException)
        {
            Console.WriteLine($"Помилка: {ex.Message}");
        }
    }

    private static Book ReadBookInput(string? existingIsbn) => new()
    {
        Isbn = existingIsbn ?? ReadNonEmptyString("ISBN: "),
        Title = ReadNonEmptyString("Назва: "),
        Author = ReadNonEmptyString("Автор: "),
        Year = ReadIntInRange("Рік видання: ", 1450, DateTime.Now.Year + 1),
        Genre = ReadNonEmptyString("Жанр: "),
        Copies = ReadIntInRange("Кількість примірників: ", 0, 10000)
    };

    private static Reader ReadReaderInput(int? existingCard) => new()
    {
        CardNumber = existingCard ?? ReadPositiveInt("Номер читацького квитка: "),
        FullName = ReadNonEmptyString("ПІБ: "),
        Phone = ReadNonEmptyString("Телефон: "),
        RegisteredAt = DateTime.Today
    };

    private static string ReadNonEmptyString(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            string? input = Console.ReadLine()?.Trim();
            if (!string.IsNullOrWhiteSpace(input)) return input;
            Console.WriteLine("Значення не може бути порожнім.");
        }
    }

    private static int ReadPositiveInt(string prompt) => ReadIntInRange(prompt, 1, int.MaxValue);

    private static int ReadIntInRange(string prompt, int min, int max)
    {
        while (true)
        {
            Console.Write(prompt);
            if (int.TryParse(Console.ReadLine()?.Trim(), out int value) && value >= min && value <= max)
                return value;
            Console.WriteLine($"Введіть ціле число від {min} до {max}.");
        }
    }

    private static int? ReadOptionalInt(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            string? input = Console.ReadLine()?.Trim();
            if (string.IsNullOrEmpty(input)) return null;
            if (int.TryParse(input, out int value)) return value;
            Console.WriteLine("Некоректне число. Спробуйте ще раз або натисніть Enter.");
        }
    }
}
