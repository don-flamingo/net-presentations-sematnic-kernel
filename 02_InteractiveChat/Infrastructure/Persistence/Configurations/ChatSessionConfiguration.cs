using System.Text.Json;
using _02_InteractiveChat.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Microsoft.SemanticKernel.ChatCompletion;

namespace _02_InteractiveChat.Infrastructure.Persistence.Configurations;

public class ChatSessionConfiguration : IEntityTypeConfiguration<ChatSession>
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public void Configure(EntityTypeBuilder<ChatSession> builder)
    {
        builder.HasKey(cs => cs.Id);
        builder.Property(cs => cs.UserId).IsRequired();

        builder.Property(cs => cs.Messages)
            .HasColumnType("jsonb")
            .HasConversion(
                new ValueConverter<List<TimestampedChatMessageContent>, string>(
                    v => JsonSerializer.Serialize(
                        v.Select(m => new MessageDto(m.Role.Label, m.Content ?? string.Empty, m.SentAt)).ToList(),
                        JsonOptions),
                    v => DeserializeMessages(v)),
                new ValueComparer<List<TimestampedChatMessageContent>>(
                    (c1, c2) => SerializeMessages(c1) == SerializeMessages(c2),
                    c => SerializeMessages(c).GetHashCode(),
                    c => c.Select(m => TimestampedChatMessageContent.Create(m.Role, m.Content ?? string.Empty, m.SentAt)).ToList()));
    }

    private static string SerializeMessages(List<TimestampedChatMessageContent>? messages)
    {
        if (messages is null) return "[]";
        return JsonSerializer.Serialize(
            messages.Select(m => new MessageDto(m.Role.Label, m.Content ?? string.Empty, m.SentAt)).ToList(),
            JsonOptions);
    }

    private static List<TimestampedChatMessageContent> DeserializeMessages(string json)
    {
        var dtos = JsonSerializer.Deserialize<List<MessageDto>>(json, JsonOptions) ?? [];
        return dtos.Select(d => TimestampedChatMessageContent.Create(
            new AuthorRole(d.Role),
            d.Content,
            d.SentAt)).ToList();
    }

    private record MessageDto(string Role, string Content, DateTimeOffset SentAt);
}
