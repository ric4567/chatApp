using ChatApp.Domain.Entities;

namespace ChatApp.Domain.Interfaces;

public interface IMessageRepository
{
    Task<Message> AddAsync(Message message, CancellationToken cancellationToken = default);

    Task<IEnumerable<Message>> GetLastMessagesAsync(int count, CancellationToken cancellationToken = default);

    Task<IEnumerable<Message>> GetLastMessagesByRoomAsync(Guid roomId, int count, CancellationToken cancellationToken = default);

    Task<int> CountAsync(CancellationToken cancellationToken = default);
}