namespace ChatApp.Domain.Interfaces;

public interface IMessageBus
{
    Task PublishAsync<T>(string queue, T message, CancellationToken cancellationToken = default);

    Task SubscribeAsync<T>(string queue, Func<T, CancellationToken, Task> handler, CancellationToken cancellationToken = default);
}