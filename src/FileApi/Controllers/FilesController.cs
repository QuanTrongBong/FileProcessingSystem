
using Microsoft.AspNetCore.Mvc;
using FileApi.Models;
using FileApi.Services;

namespace FileApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class FilesController : ControllerBase
{
    private readonly FileStorageService _fileStorageService;

    private const long MaxFileSize = 10 * 1024 * 1024; // 10 MB

    private static readonly string[] AllowedExtensions =
    {
        ".pdf",
        ".doc",
        ".docx",
        ".txt",
        ".jpg",
        ".jpeg",
        ".png"
    };

    public FilesController(FileStorageService fileStorageService)
    {
        _fileStorageService = fileStorageService;
    }

    [HttpPost("upload")]
    public async Task<IActionResult> Upload(
        IFormFile? file,
        CancellationToken cancellationToken)
    {
        // Kiểm tra file
        if (file == null || file.Length == 0)
        {
            return BadRequest(new
            {
                Message = "Vui long chon file de upload."
            });
        }

        // Kiểm tra dung lượng
        if (file.Length > MaxFileSize)
        {
            return BadRequest(new
            {
                Message = "File khong duoc vuot qua 10 MB."
            });
        }

        // Lấy phần mở rộng
        string extension = Path.GetExtension(file.FileName)
            .ToLowerInvariant();

        // Kiểm tra định dạng
        if (!AllowedExtensions.Contains(extension))
        {
            return BadRequest(new
            {
                Message = "Dinh dang file khong duoc ho tro."
            });
        }

        // Lưu file
        string storedFileName = await _fileStorageService.SaveAsync(
            file,
            extension,
            cancellationToken
        );

        // Tạo thông tin phản hồi
        var response = new FileUploadResponse
        {
            Id = Guid.NewGuid(),
            OriginalFileName = Path.GetFileName(file.FileName),
            StoredFileName = storedFileName,
            ContentType = file.ContentType,
            Size = file.Length,
            UploadedAtUtc = DateTime.UtcNow,
            Status = "Uploaded"
        };

        return Ok(response);
    }
}
