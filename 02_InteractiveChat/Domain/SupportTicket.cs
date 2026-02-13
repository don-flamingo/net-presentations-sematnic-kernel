namespace _02_InteractiveChat.Domain;

public class SupportTicket
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public string Subject { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; private set; }

    private SupportTicket() { }

    public static SupportTicket Create(Guid userId, string subject, string description, DateTimeOffset now)
    {
        return new SupportTicket
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Subject = subject,
            Description = description,
            CreatedAt = now
        };
    }
}
