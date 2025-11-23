using ChatApp.Domain.Entities;

namespace ChatApp.Domain.Interfaces;

public interface IRoomRepository
{
    Task<Room?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Room?> GetByNameAsync(string name, CancellationToken cancellationToken = default);

    Task<IEnumerable<Room>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<Room> AddAsync(Room room, CancellationToken cancellationToken = default);

    Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default);
}