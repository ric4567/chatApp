using ChatApp.Domain.Interfaces;

namespace ChatApp.Tests.Helpers;

public class MockMessageBus : IMessageBus
{
    private readonly Dictionary<string, List<object>> _messages = new();

    public Task PublishAsync<T>(string queue, T message, CancellationToken cancellationToken = default)
    {
        if (!_messages.ContainsKey(queue))
        {
            _messages[queue] = new List<object>();
        }
        _messages[queue].Add(message!);
        return Task.CompletedTask;
    }

    public Task SubscribeAsync<T>(string queue, Func<T, CancellationToken, Task> handler, CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }

    public List<T> GetPublishedMessages<T>(string queue)
    {
        if (!_messages.ContainsKey(queue))
        {
            return new List<T>();
        }
        return _messages[queue].OfType<T>().ToList();
    }

    public void Clear()
    {
        _messages.Clear();
    }
}