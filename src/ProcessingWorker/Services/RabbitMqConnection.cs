using Microsoft.Extensions.Configuration;
using RabbitMQ.Client;

namespace ProcessingWorker.Services;

public class RabbitMqConnection : IDisposable
{
    private readonly ConnectionFactory _factory;
    private IConnection? _connection;

    public RabbitMqConnection(IConfiguration configuration)
    {
        _factory = new ConnectionFactory
        {
            HostName = configuration["RabbitMQ:Host"] ?? "localhost",
            Port = int.Parse(configuration["RabbitMQ:Port"] ?? "5672"),
            UserName = configuration["RabbitMQ:Username"] ?? "appuser",
            Password = configuration["RabbitMQ:Password"]
                ?? throw new InvalidOperationException("RabbitMQ password is missing."),
            VirtualHost = configuration["RabbitMQ:VirtualHost"] ?? "/",
            DispatchConsumersAsync = true
        };
    }

    public IConnection GetConnection()
    {
        if (_connection == null || !_connection.IsOpen)
        {
            _connection?.Dispose();
            _connection = _factory.CreateConnection();
        }

        return _connection;
    }

    public void Dispose()
    {
        _connection?.Dispose();
    }
}
