
using Microsoft.AspNetCore.Mvc;
using FileApi.Models;
using FileApi.Services;
using ProcessingWorker;
using Shared;

namespace FileApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class FilesController : ControllerBase
{
    private readonly FileStorageService _fileStorageService;
    private readonly FileMetadataService _metadataService;
    private readonly FileProcessingQueue _queue;

    private const long MaxFileSize = 10 * 1024 * 1024;

    private static readonly string[] AllowedExtensions =
    {
        ".pdf", ".doc", ".docx", ".txt",
        ".jpg", ".jpeg", ".png"
    };

    public FilesController(
        FileStorageService fileStorageService,
        FileMetadataService metadataService,
        FileProcessingQueue queue)
    {
        _fileStorageService = fileStorageService;
        _metadataService = metadataService;
        _queue = queue;
    }

    // 1. Upload file
    [HttpPost("upload")]
    public async Task<IActionResult> Upload(
        IFormFile? file,
        CancellationToken cancellationToken)
    {
        if (file == null || file.Length == 0)
            return BadRequest(new { Message = "Vui long chon file de upload." });

        if (file.Length > MaxFileSize)
            return BadRequest(new { Message = "File khong duoc vuot qua 10 MB." });

        string extension = Path.GetExtension(file.FileName)
            .ToLowerInvariant();

        if (!AllowedExtensions.Contains(extension))
            return BadRequest(new { Message = "Dinh dang file khong duoc ho tro." });

        string storedFileName = await _fileStorageService.SaveAsync(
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

        await _metadataService.AddAsync(metadata);

        await _queue.QueueFileAsync(metadata.Id, cancellationToken);

        var response = new FileUploadResponse
        {
            Id = metadata.Id,
            OriginalFileName = metadata.OriginalFileName,
            StoredFileName = metadata.StoredFileName,
            ContentType = metadata.ContentType,
            Size = metadata.Size,
            UploadedAtUtc = metadata.UploadedAtUtc,
            Status = metadata.Status
        };

        return Ok(response);
    }

    // 2. Lấy danh sách file
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var files = await _metadataService.GetAllAsync();
        return Ok(files);
    }

    // 3. Tìm kiếm file theo tên
    [HttpGet("search")]
    public async Task<IActionResult> Search([FromQuery] string keyword)
    {
        if (string.IsNullOrWhiteSpace(keyword))
        {
            return BadRequest(new
            {
                Message = "Vui long nhap tu khoa tim kiem."
            });
        }

        var files = await _metadataService.SearchAsync(keyword);

        return Ok(files);
    }

    // 4. Lấy thông tin file theo ID
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var file = await _metadataService.GetByIdAsync(id);

        if (file == null)
            return NotFound(new { Message = "Khong tim thay file." });

        return Ok(file);
    }

    // 5. Tải file theo ID
    [HttpGet("{id:guid}/download")]
    public async Task<IActionResult> Download(Guid id)
    {
        var metadata = await _metadataService.GetByIdAsync(id);

        if (metadata == null)
            return NotFound(new { Message = "Khong tim thay file." });

        string filePath = _fileStorageService.GetFilePath(
            metadata.StoredFileName);

        if (!System.IO.File.Exists(filePath))
            return NotFound(new { Message = "File khong ton tai tren he thong." });

        return PhysicalFile(
            filePath,
            metadata.ContentType,
            metadata.OriginalFileName);
    }

    // 6. Xóa file theo ID
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var deleted = await _metadataService.DeleteAsync(id);

        if (!deleted)
        {
            return NotFound(new
            {
                Message = "Khong tim thay file de xoa."
            });
        }

        return Ok(new
        {
            Message = "Xoa file thanh cong.",
            Id = id
        });
    }
}
