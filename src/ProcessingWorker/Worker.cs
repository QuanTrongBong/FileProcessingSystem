using Shared;

namespace ProcessingWorker;

public class Worker(
    FileProcessingQueue queue,
    IServiceScopeFactory scopeFactory,
    ILogger<Worker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        logger.LogInformation("File Processing Worker started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                Guid fileId = await queue.DequeueAsync(stoppingToken);

                using var scope = scopeFactory.CreateScope();

                var metadataStore =
                    scope.ServiceProvider.GetRequiredService<IFileMetadataStore>();

                await metadataStore.UpdateStatusAsync(fileId, "Processing");

                bool exists = await metadataStore.StoredFileExistsAsync(fileId);

                string status = exists ? "Completed" : "Failed";

                await metadataStore.UpdateStatusAsync(fileId, status);

                logger.LogInformation(
                    "File {FileId} processing result: {Status}",
                    fileId,
                    status);
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error while processing file.");
            }
        }

        logger.LogInformation("File Processing Worker stopped.");
    }
}