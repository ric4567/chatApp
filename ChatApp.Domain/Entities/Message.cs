namespace ChatApp.Domain.Entities;

public class Message
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid RoomId { get; set; }
    public string Content { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public bool IsBotMessage { get; set; }

    public ApplicationUser User { get; set; } = null!;
    public Room Room { get; set; } = null!;
}