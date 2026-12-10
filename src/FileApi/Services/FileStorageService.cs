
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Shared;

namespace FileApi.Services;

public class FileStorageService
{
    private readonly IWebHostEnvironment _environment;

    private static readonly SemaphoreSlim FileLock = new(1, 1);

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    public FileStorageService(IWebHostEnvironment environment)
    {
        _environment = environment;
    }

    private string GetStorageDirectory()
    {
        string directory = Path.GetFullPath(
            Path.Combine(
                _environment.ContentRootPath,
                "..",
                "..",
                "storage"
            )
        );

        Directory.CreateDirectory(directory);
        return directory;
    }

    private string GetUploadDirectory()
    {
        string directory = Path.Combine(
            GetStorageDirectory(),
            "uploads"
        );

        Directory.CreateDirectory(directory);
        return directory;
    }

    private string GetMetadataFilePath()
    {
        string directory = Path.Combine(
            GetStorageDirectory(),
            "metadata"
        );

        Directory.CreateDirectory(directory);

        return Path.Combine(directory, "files.json");
    }

    public async Task<string> SaveAsync(
        IFormFile file,
        string extension,
        CancellationToken cancellationToken)
    {
        string directory = GetUploadDirectory();

        string storedFileName =
            Guid.NewGuid().ToString("N") + extension;

        string filePath = Path.Combine(
            directory,
            storedFileName
        );

        await using var stream = new FileStream(
            filePath,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            81920,
            FileOptions.Asynchronous
        );

        await file.CopyToAsync(stream, cancellationToken);

        return storedFileName;
    }

    private async Task<List<FileMetadata>> ReadMetadataAsync(
        CancellationToken cancellationToken)
    {
        string path = GetMetadataFilePath();

        if (!File.Exists(path))
        {
            return new List<FileMetadata>();
        }

        string json = await File.ReadAllTextAsync(
            path,
            cancellationToken
        );

        return JsonSerializer.Deserialize<List<FileMetadata>>(json)
            ?? new List<FileMetadata>();
    }

    public async Task SaveMetadataAsync(
        FileMetadata metadata,
        CancellationToken cancellationToken)
    {
        await FileLock.WaitAsync(cancellationToken);

        try
        {
            List<FileMetadata> files =
                await ReadMetadataAsync(cancellationToken);

            files.Add(metadata);

            string json = JsonSerializer.Serialize(
                files,
                JsonOptions
            );

            await File.WriteAllTextAsync(
                GetMetadataFilePath(),
                json,
                cancellationToken
            );
        }
        finally
        {
            FileLock.Release();
        }
    }

    public async Task<List<FileMetadata>> GetAllMetadataAsync(
        CancellationToken cancellationToken)
    {
        await FileLock.WaitAsync(cancellationToken);

        try
        {
            return await ReadMetadataAsync(cancellationToken);
        }
        finally
        {
            FileLock.Release();
        }
    }

    public async Task<FileMetadata?> GetMetadataByIdAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        List<FileMetadata> files =
            await GetAllMetadataAsync(cancellationToken);

        return files.FirstOrDefault(x => x.Id == id);
    }

    public string? GetFilePath(string storedFileName)
    {
        // Chỉ chấp nhận tên file, không chấp nhận đường dẫn
        if (string.IsNullOrWhiteSpace(storedFileName) ||
            Path.GetFileName(storedFileName) != storedFileName)
        {
            return null;
        }

        string filePath = Path.Combine(
            GetUploadDirectory(),
            storedFileName
        );

        return File.Exists(filePath) ? filePath : null;
    }
}
