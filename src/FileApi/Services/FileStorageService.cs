
using Microsoft.AspNetCore.Hosting;

namespace FileApi.Services;

public class FileStorageService
{
    private readonly IWebHostEnvironment _environment;

    public FileStorageService(IWebHostEnvironment environment)
    {
        _environment = environment;
    }

    private string GetUploadDirectory()
    {
        string directory = Path.GetFullPath(
            Path.Combine(
                _environment.ContentRootPath,
                "..",
                "..",
                "storage",
                "uploads"
            )
        );

        Directory.CreateDirectory(directory);

        return directory;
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
}