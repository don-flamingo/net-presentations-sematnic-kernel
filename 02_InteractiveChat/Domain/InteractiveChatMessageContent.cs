using System.Text.Json.Serialization;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;

namespace _02_InteractiveChat.Domain;

public class InteractiveChatMessageContent : ChatMessageContent
{
    [JsonInclude]
    public DateTimeOffset SentAt { get; private set; }

    [JsonInclude]
    public bool IsSummary { get; private set; }

    private InteractiveChatMessageContent() { }

    public static InteractiveChatMessageContent CreateFrom(
        AuthorRole role, string content, DateTimeOffset sentAt, bool isSummary = false)
    {
        return new InteractiveChatMessageContent
        {
            Role = role,
            Content = content,
            SentAt = sentAt,
            IsSummary = isSummary
        };
    }

    public static InteractiveChatMessageContent CreateFrom(
        AuthorRole role, IEnumerable<KernelContent> items, DateTimeOffset sentAt, bool isSummary = false)
    {
        var msg = new InteractiveChatMessageContent
        {
            Role = role,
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

    public static InteractiveChatMessageContent CreateFrom(
        ChatMessageContent source, DateTimeOffset sentAt, bool isSummary = false)
    {
        var msg = new InteractiveChatMessageContent
        {
            Role = source.Role,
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
