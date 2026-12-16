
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
            Path.Combine(
                environment.ContentRootPath,
                "..",
                "..",
                "storage"
            )
        );

        string metadataDirectory = Path.Combine(
            storageRoot,
            "metadata"
        );

        _metadataPath = Path.Combine(
            metadataDirectory,
            "files.json"
        );

        _uploadPath = Path.Combine(
            storageRoot,
            "uploads"
        );

        Directory.CreateDirectory(metadataDirectory);
        Directory.CreateDirectory(_uploadPath);

        if (!File.Exists(_metadataPath))
        {
            File.WriteAllText(_metadataPath, "[]");
        }
    }

    // Đọc dữ liệu metadata
    private async Task<List<FileMetadata>> ReadAsync()
    {
        string json = await File.ReadAllTextAsync(_metadataPath);

        return JsonSerializer.Deserialize<List<FileMetadata>>(json)
               ?? new List<FileMetadata>();
    }

    // Ghi dữ liệu metadata
    private async Task WriteAsync(List<FileMetadata> files)
    {
        string json = JsonSerializer.Serialize(
            files,
            new JsonSerializerOptions
            {
                WriteIndented = true
            }
        );

        await File.WriteAllTextAsync(_metadataPath, json);
    }

    // 1. Lấy danh sách tất cả file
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

    // 2. Lấy file theo ID
    public async Task<FileMetadata?> GetByIdAsync(Guid id)
    {
        var files = await GetAllAsync();

        return files.FirstOrDefault(x => x.Id == id);
    }

    // 3. Thêm metadata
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

    // 4. Cập nhật trạng thái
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

    // 5. Kiểm tra file có tồn tại
    public async Task<bool> StoredFileExistsAsync(Guid id)
    {
        var metadata = await GetByIdAsync(id);

        if (metadata == null)
            return false;

        string storedName = Path.GetFileName(
            metadata.StoredFileName
        );

        if (storedName != metadata.StoredFileName)
            return false;

        string filePath = Path.Combine(
            _uploadPath,
            storedName
        );

        return File.Exists(filePath);
    }

    // 6. Xóa file và metadata
    public async Task<bool> DeleteAsync(Guid id)
    {
        await FileLock.WaitAsync();

        try
        {
            var files = await ReadAsync();

            var metadata = files.FirstOrDefault(
                x => x.Id == id
            );

            if (metadata == null)
                return false;

            string storedName = Path.GetFileName(
                metadata.StoredFileName
            );

            if (storedName != metadata.StoredFileName)
                return false;

            string filePath = Path.Combine(
                _uploadPath,
                storedName
            );

            // Xóa file vật lý
            if (File.Exists(filePath))
            {
                File.Delete(filePath);
            }

            // Xóa metadata
            files.Remove(metadata);

            await WriteAsync(files);

            return true;
        }
        finally
        {
            FileLock.Release();
        }
    }

    // 7. Tìm kiếm file theo tên
    public async Task<List<FileMetadata>> SearchAsync(string keyword)
    {
        var files = await GetAllAsync();

        if (string.IsNullOrWhiteSpace(keyword))
            return files;

        return files
            .Where(x => x.OriginalFileName.Contains(
                keyword.Trim(),
                StringComparison.OrdinalIgnoreCase
            ))
            .ToList();
    }
}
