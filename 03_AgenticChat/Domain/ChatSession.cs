using System.Text.Json.Serialization;

namespace _03_AgenticChat.Domain;

public class ChatSession
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }

    [JsonInclude]
    public List<AgenticChatMessageContent> Messages { get; private set; } = [];

    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset LastMessagedAt { get; private set; }

    private ChatSession() { }

    public static ChatSession Create(Guid userId, DateTimeOffset now)
    {
        return new ChatSession
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            CreatedAt = now,
            LastMessagedAt = now,
            Messages = []
        };
    }

    public void AddMessage(AgenticChatMessageContent message, DateTimeOffset now)
    {
        Messages.Add(message);
        Messages = Messages.ToList();
        LastMessagedAt = now;
    }
}
