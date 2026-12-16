
using FileApi.Models;
using FileApi.Services;
using ProcessingWorker;
using Shared;
using ProcessingWorker.Services;
var builder = WebApplication.CreateBuilder(args);

// Đăng ký dịch vụ
builder.Services.AddScoped<FileStorageService>();

builder.Services.AddScoped<FileMetadataService>();

builder.Services.AddScoped<IFileMetadataStore>(
    provider => provider.GetRequiredService<FileMetadataService>()
);

builder.Services.AddSingleton<FileProcessingQueue>();
builder.Services.AddSingleton<RabbitMqConnection>();

// Tạm thời giữ Worker chạy cùng API.
// Tuần 6 sẽ tách Worker thành service độc lập.
builder.Services.AddHostedService<ProcessingWorker.Worker>();

var app = builder.Build();

// 1. Upload file
app.MapPost("/api/files/upload", async (
    IFormFile? file,
    FileStorageService storage,
    IFileMetadataStore metadataStore,
    FileProcessingQueue queue,
    CancellationToken cancellationToken) =>
{
    if (file == null || file.Length == 0)
        return Results.BadRequest(new { Message = "Vui long chon file." });

    if (file.Length > 10 * 1024 * 1024)
        return Results.BadRequest(new { Message = "File khong duoc vuot qua 10 MB." });

    string extension = Path.GetExtension(file.FileName).ToLowerInvariant();

    string[] allowedExtensions =
    {
        ".pdf", ".doc", ".docx", ".txt",
        ".jpg", ".jpeg", ".png"
    };

    if (!allowedExtensions.Contains(extension))
        return Results.BadRequest(new { Message = "Dinh dang file khong duoc ho tro." });

    string storedFileName = await storage.SaveAsync(
        file, extension, cancellationToken);

    var metadata = new FileMetadata
    {
        Id = Guid.NewGuid(),
        OriginalFileName = Path.GetFileName(file.FileName),
        StoredFileName = storedFileName,
        ContentType = file.ContentType,
        Extension = extension,
        Size = file.Length,
        UploadedAtUtc = DateTime.UtcNow,
        Status = "Uploaded"
    };

    await metadataStore.AddAsync(metadata);
    await queue.QueueFileAsync(metadata.Id, cancellationToken);

    return Results.Ok(new FileUploadResponse
    {
        Id = metadata.Id,
        OriginalFileName = metadata.OriginalFileName,
        StoredFileName = metadata.StoredFileName,
        ContentType = metadata.ContentType,
        Size = metadata.Size,
        UploadedAtUtc = metadata.UploadedAtUtc,
        Status = metadata.Status
    });
})
.DisableAntiforgery();

// 2. Lấy danh sách file
app.MapGet("/api/files", async (IFileMetadataStore store) =>
{
    return Results.Ok(await store.GetAllAsync());
});

// 3. Lấy file theo ID
app.MapGet("/api/files/{id:guid}", async (
    Guid id, IFileMetadataStore store) =>
{
    var file = await store.GetByIdAsync(id);

    return file == null
        ? Results.NotFound(new { Message = "Khong tim thay file." })
        : Results.Ok(file);
});

// 4. Tải file
app.MapGet("/api/files/{id:guid}/download", async (
    Guid id,
    IFileMetadataStore store,
    FileStorageService storage) =>
{
    var metadata = await store.GetByIdAsync(id);

    if (metadata == null)
        return Results.NotFound(new { Message = "Khong tim thay file." });

    string path = storage.GetFilePath(metadata.StoredFileName);

    if (!File.Exists(path))
        return Results.NotFound(new { Message = "File khong ton tai." });

    return Results.File(
        path,
        metadata.ContentType,
        metadata.OriginalFileName
    );
});

// 5. Tìm kiếm file
app.MapGet("/api/files/search", async (
    string? keyword,
    IFileMetadataStore store) =>
{
    var files = await store.SearchAsync(keyword ?? "");

    return Results.Ok(files);
});

// 6. Xóa file
app.MapDelete("/api/files/{id:guid}", async (
    Guid id, IFileMetadataStore store) =>
{
    bool deleted = await store.DeleteAsync(id);

    return deleted
        ? Results.Ok(new { Message = "Xoa file thanh cong.", Id = id })
        : Results.NotFound(new { Message = "Khong tim thay file de xoa." });
});

app.Run();


