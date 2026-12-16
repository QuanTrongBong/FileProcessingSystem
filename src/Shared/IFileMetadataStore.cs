namespace Shared;

public interface IFileMetadataStore
{
    Task<List<FileMetadata>> GetAllAsync();

    Task<FileMetadata?> GetByIdAsync(Guid id);

    Task AddAsync(FileMetadata metadata);

    Task UpdateStatusAsync(Guid id, string status);

    Task<bool> StoredFileExistsAsync(Guid id);

    Task<bool> DeleteAsync(Guid id);

    Task<List<FileMetadata>> SearchAsync(string keyword);
}