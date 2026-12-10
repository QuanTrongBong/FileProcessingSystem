
using System.Threading.Channels;

namespace ProcessingWorker;

public class FileProcessingQueue
{
    private readonly Channel<Guid> _queue =
        Channel.CreateUnbounded<Guid>();

    public ValueTask QueueFileAsync(
        Guid fileId,
        CancellationToken cancellationToken = default)
    {
        return _queue.Writer.WriteAsync(
            fileId,
            cancellationToken
        );
    }

    public ValueTask<Guid> DequeueAsync(
        CancellationToken cancellationToken)
    {
        return _queue.Reader.ReadAsync(cancellationToken);
    }
}
