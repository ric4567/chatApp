using ChatApp.Domain.Entities;
using ChatApp.Domain.Interfaces;
using ChatApp.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ChatApp.Infrastructure.Repositories;

public class MessageRepository : IMessageRepository
{
    private readonly ApplicationDbContext _context;

    public MessageRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Message> AddAsync(Message message, CancellationToken cancellationToken = default)
    {
        await _context.Messages.AddAsync(message, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
        await _context.Entry(message).Reference(m => m.User).LoadAsync(cancellationToken);
        return message;
    }

    public async Task<IEnumerable<Message>> GetLastMessagesAsync(int count, CancellationToken cancellationToken = default)
    {
        return await _context.Messages
            .Include(m => m.User)
            .Include(m => m.Room)
            .OrderByDescending(m => m.CreatedAt)
            .Take(count)
            .OrderBy(m => m.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<Message>> GetLastMessagesByRoomAsync(Guid roomId, int count, CancellationToken cancellationToken = default)
    {
        return await _context.Messages
            .Include(m => m.User)
            .Include(m => m.Room)
            .Where(m => m.RoomId == roomId)
            .OrderByDescending(m => m.CreatedAt)
            .Take(count)
            .OrderBy(m => m.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<int> CountAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Messages.CountAsync(cancellationToken);
    }
}