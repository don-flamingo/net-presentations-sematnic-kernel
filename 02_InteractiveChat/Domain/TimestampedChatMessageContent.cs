using System.Text.Json.Serialization;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;

namespace _02_InteractiveChat.Domain;

public class TimestampedChatMessageContent : ChatMessageContent
{
    [JsonInclude]
    public DateTimeOffset SentAt { get; private set; }

    private TimestampedChatMessageContent() { }

    public static TimestampedChatMessageContent Create(AuthorRole role, string content, DateTimeOffset sentAt)
    {
        return new TimestampedChatMessageContent
        {
            Role = role,
            Content = content,
            SentAt = sentAt
        };
    }
}
