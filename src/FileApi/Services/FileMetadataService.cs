using System.Text.Json;
using Shared;

namespace FileApi.Services;

public class FileMetadataService : IFileMetadataStore
{
    private readonly string _metadataPath;
    private readonly string _uploadPath;

    private static readonly SemaphoreSlim FileLock = new(1, 1);

    public FileMetadataService(IWebHostEnvironment environment)
    {
        string storageRoot = Path.GetFullPath(
            Path.Combine(environment.ContentRootPath, "..", "..", "storage")
        );

        string metadataDirectory = Path.Combine(storageRoot, "metadata");

        _metadataPath = Path.Combine(metadataDirectory, "files.json");
        _uploadPath = Path.Combine(storageRoot, "uploads");

        Directory.CreateDirectory(metadataDirectory);
        Directory.CreateDirectory(_uploadPath);

        if (!File.Exists(_metadataPath))
            File.WriteAllText(_metadataPath, "[]");
    }

    private async Task<List<FileMetadata>> ReadAsync()
    {
        string json = await File.ReadAllTextAsync(_metadataPath);

        return JsonSerializer.Deserialize<List<FileMetadata>>(json)
               ?? new List<FileMetadata>();
    }

    private async Task WriteAsync(List<FileMetadata> files)
    {
        string json = JsonSerializer.Serialize(
            files,
            new JsonSerializerOptions { WriteIndented = true }
        );

        await File.WriteAllTextAsync(_metadataPath, json);
    }

    public async Task<List<FileMetadata>> GetAllAsync()
    {
        await FileLock.WaitAsync();

        try
        {
            return await ReadAsync();
        }
        finally
        {
            FileLock.Release();
        }
    }

    public async Task<FileMetadata?> GetByIdAsync(Guid id)
    {
        var files = await GetAllAsync();

        return files.FirstOrDefault(x => x.Id == id);
    }

    public async Task AddAsync(FileMetadata metadata)
    {
        await FileLock.WaitAsync();

        try
        {
            var files = await ReadAsync();
            files.Add(metadata);
            await WriteAsync(files);
        }
        finally
        {
            FileLock.Release();
        }
    }

    public async Task UpdateStatusAsync(Guid id, string status)
    {
        await FileLock.WaitAsync();

        try
        {
            var files = await ReadAsync();

            var file = files.FirstOrDefault(x => x.Id == id);

            if (file != null)
            {
                file.Status = status;
                await WriteAsync(files);
            }
        }
        finally
        {
            FileLock.Release();
        }
    }

    public async Task<bool> StoredFileExistsAsync(Guid id)
    {
        var metadata = await GetByIdAsync(id);

        if (metadata == null)
            return false;

        string storedName = Path.GetFileName(metadata.StoredFileName);

        if (storedName != metadata.StoredFileName)
            return false;

        return File.Exists(Path.Combine(_uploadPath, storedName));
    }
}