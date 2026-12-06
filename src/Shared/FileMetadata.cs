
namespace Shared;

public class FileMetadata
{
    public Guid Id { get; set; }

    public string OriginalFileName { get; set; } = string.Empty;

    public string StoredFileName { get; set; } = string.Empty;

    public string ContentType { get; set; } = string.Empty;

    public string Extension { get; set; } = string.Empty;

    public long Size { get; set; }

    public DateTime UploadedAtUtc { get; set; }

    public string Status { get; set; } = "Uploaded";
}
