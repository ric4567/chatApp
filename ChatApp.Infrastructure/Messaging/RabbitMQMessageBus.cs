using ChatApp.Domain.Interfaces;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text;
using System.Text.Json;

namespace ChatApp.Infrastructure.Messaging;

public class RabbitMQMessageBus : IMessageBus, IDisposable
{
    private readonly IConnection _connection;
    private readonly IModel _channel;
    private readonly ILogger<RabbitMQMessageBus> _logger;
    private readonly Dictionary<string, IModel> _consumerChannels = new();

    public RabbitMQMessageBus(string connectionString, ILogger<RabbitMQMessageBus> logger)
    {
        _logger = logger;
        var factory = new ConnectionFactory { Uri = new Uri(connectionString) };
        _connection = factory.CreateConnection();
        _channel = _connection.CreateModel();
    }

    public async Task PublishAsync<T>(string queue, T message, CancellationToken cancellationToken = default)
    {
        _channel.QueueDeclare(queue: queue, durable: true, exclusive: false, autoDelete: false);

        var json = JsonSerializer.Serialize(message);
        var body = Encoding.UTF8.GetBytes(json);

        var properties = _channel.CreateBasicProperties();
        properties.Persistent = true;

        _channel.BasicPublish(exchange: "", routingKey: queue, basicProperties: properties, body: body);

        _logger.LogDebug("Published message to queue {Queue}", queue);

        await Task.CompletedTask;
    }

    public async Task SubscribeAsync<T>(string queue, Func<T, CancellationToken, Task> handler, CancellationToken cancellationToken = default)
    {
        var channel = _connection.CreateModel();
        channel.QueueDeclare(queue: queue, durable: true, exclusive: false, autoDelete: false);
        channel.BasicQos(prefetchSize: 0, prefetchCount: 1, global: false);

        var consumer = new EventingBasicConsumer(channel);

        consumer.Received += async (model, ea) =>
        {
            try
            {
                var body = ea.Body.ToArray();
                var json = Encoding.UTF8.GetString(body);
                var message = JsonSerializer.Deserialize<T>(json);

                if (message != null)
                {
                    await handler(message, cancellationToken);
                    channel.BasicAck(deliveryTag: ea.DeliveryTag, multiple: false);
                    _logger.LogDebug("Processed message from queue {Queue}", queue);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing message from queue {Queue}", queue);
                channel.BasicNack(deliveryTag: ea.DeliveryTag, multiple: false, requeue: true);
            }
        };

        channel.BasicConsume(queue: queue, autoAck: false, consumer: consumer);
        _consumerChannels[queue] = channel;

        _logger.LogInformation("Subscribed to queue {Queue}", queue);

        await Task.CompletedTask;
    }

    public void Dispose()
    {
        foreach (var channel in _consumerChannels.Values)
        {
            channel.Close();
            channel.Dispose();
        }

        _channel.Close();
        _channel.Dispose();
        _connection.Close();
        _connection.Dispose();
    }
}