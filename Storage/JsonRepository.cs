using System.Text.Json;

namespace Library.Storage;

// JSON file repository using System.Text.Json and async file I/O.
public class JsonRepository : IRepository
{
    private readonly string _filePath;
    private readonly JsonSerializerOptions _jsonOptions;

    public JsonRepository(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("File path cannot be empty.", nameof(filePath));
        }

        _filePath = filePath;
        _jsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };
    }

    public LibraryData Load()
    {
        return LoadAsync().GetAwaiter().GetResult();
    }

    public void Save(LibraryData data)
    {
        SaveAsync(data).GetAwaiter().GetResult();
    }

    public async Task<LibraryData> LoadAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(_filePath))
        {
            return new LibraryData();
        }

        string json = await File.ReadAllTextAsync(_filePath, cancellationToken);
        if (string.IsNullOrWhiteSpace(json))
        {
            return new LibraryData();
        }

        LibraryData? data = JsonSerializer.Deserialize<LibraryData>(json, _jsonOptions);
        return data ?? new LibraryData();
    }

    public async Task SaveAsync(LibraryData data, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(data);

        string? directory = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrWhiteSpace(directory) && !Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }

        // Write to a temporary file first to avoid corrupting data on crash.
        string tempPath = _filePath + ".tmp";
        string json = JsonSerializer.Serialize(data, _jsonOptions);
        await File.WriteAllTextAsync(tempPath, json, cancellationToken);
        File.Move(tempPath, _filePath, overwrite: true);
    }
}
