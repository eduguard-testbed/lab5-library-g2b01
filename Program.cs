using System.Text;
using Library.Services;
using Library.Storage;
using Library.UI;

namespace Library;

public static class Program
{
    private const string DataFileName = "library_data.json";

    public static async Task Main()
    {
        Console.InputEncoding = Encoding.UTF8;
        Console.OutputEncoding = Encoding.UTF8;

        string dataPath = Path.Combine(AppContext.BaseDirectory, DataFileName);
        IRepository repository = new JsonRepository(dataPath);
        ILibraryService libraryService = new LibraryService(repository);

        try
        {
            await libraryService.LoadAsync();
            if (libraryService.GetAllBooks().Count == 0 && libraryService.GetAllReaders().Count == 0)
            {
                libraryService.SeedSampleData();
                await libraryService.SaveAsync();
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Не вдалося завантажити дані з файлу: {ex.Message}");
            Console.WriteLine("Програма почне роботу з порожнім сховищем.");
        }

        var menu = new ConsoleMenu(libraryService);
        await menu.RunAsync();
    }
}
