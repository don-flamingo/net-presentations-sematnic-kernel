using System.Text.Json.Serialization;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;

namespace _03_AgenticChat.Domain;

public class AgenticChatMessageContent : ChatMessageContent
{
    [JsonInclude]
    public DateTimeOffset SentAt { get; private set; }

    [JsonInclude]
    public bool IsSummary { get; private set; }

    private AgenticChatMessageContent() { }

    public static AgenticChatMessageContent CreateFrom(
        AuthorRole role, string content, DateTimeOffset sentAt,
        string? authorName = null, bool isSummary = false)
    {
        return new AgenticChatMessageContent
        {
            Role = role,
            Content = content,
            AuthorName = authorName,
            SentAt = sentAt,
            IsSummary = isSummary
        };
    }

    public static AgenticChatMessageContent CreateFrom(
        AuthorRole role, IEnumerable<KernelContent> items, DateTimeOffset sentAt,
        string? authorName = null, bool isSummary = false)
    {
        var msg = new AgenticChatMessageContent
        {
            Role = role,
            AuthorName = authorName,
            SentAt = sentAt,
            IsSummary = isSummary
        };

        msg.Items.Clear();
        foreach (var item in items)
        {
            msg.Items.Add(item);
        }

        return msg;
    }

    public static AgenticChatMessageContent CreateFrom(
        ChatMessageContent source, DateTimeOffset sentAt, bool isSummary = false)
    {
        var msg = new AgenticChatMessageContent
        {
            Role = source.Role,
            AuthorName = source.AuthorName,
            SentAt = sentAt,
            IsSummary = isSummary
        };

        // Copy all items from source (FunctionCallContent, FunctionResultContent, TextContent)
        msg.Items.Clear();
        foreach (var item in source.Items)
        {
            msg.Items.Add(item);
        }

        return msg;
    }
}
