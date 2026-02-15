using System.Text.Json;
using _03_AgenticChat.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;

namespace _03_AgenticChat.Infrastructure.Persistence.Configurations;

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
                new ValueConverter<List<AgenticChatMessageContent>, string>(
                    v => Serialize(v),
                    v => Deserialize(v)),
                new ValueComparer<List<AgenticChatMessageContent>>(
                    (c1, c2) => Serialize(c1) == Serialize(c2),
                    c => Serialize(c).GetHashCode(),
                    c => Deserialize(Serialize(c))));
    }

    private static string Serialize(List<AgenticChatMessageContent>? messages)
    {
        if (messages is null) return "[]";
        return JsonSerializer.Serialize(messages.Select(ToDto).ToList(), JsonOptions);
    }

    private static List<AgenticChatMessageContent> Deserialize(string json)
    {
        var dtos = JsonSerializer.Deserialize<List<MessageDto>>(json, JsonOptions) ?? [];
        var messages = new List<AgenticChatMessageContent>(dtos.Count);

        // Track last function calls for pairing with legacy tool results
        List<FunctionCallDto>? lastFunctionCalls = null;

        foreach (var d in dtos)
        {
            var role = new AuthorRole(d.Role);

            // New structured format — FunctionCalls/FunctionResults as dedicated fields
            if (d.FunctionCalls is { Count: > 0 })
            {
                lastFunctionCalls = d.FunctionCalls;
                messages.Add(FromFunctionCallsDto(role, d));
                continue;
            }

            if (d.FunctionResults is { Count: > 0 })
            {
                lastFunctionCalls = null;
                messages.Add(FromFunctionResultsDto(role, d));
                continue;
            }

            // Legacy: assistant tool call — Content contains serialized FunctionCallDto JSON
            if (d.Content is not null && d.Role.Equals("Assistant", StringComparison.OrdinalIgnoreCase))
            {
                var calls = TryDeserializeLegacyFunctionCalls(d.Content);
                if (calls is { Count: > 0 })
                {
                    lastFunctionCalls = calls;
                    d.FunctionCalls = calls;
                    messages.Add(FromFunctionCallsDto(role, d));
                    continue;
                }
            }

            // Legacy: tool result — Content contains raw result data (e.g. product JSON);
            // pair with the preceding function call to reconstruct FunctionResultContent
            if (d.Content is not null
                && d.Role.Equals("tool", StringComparison.OrdinalIgnoreCase)
                && lastFunctionCalls is { Count: > 0 })
            {
                d.FunctionResults = lastFunctionCalls.Select(fc => new FunctionResultDto
                {
                    PluginName = fc.PluginName,
                    FunctionName = fc.FunctionName,
                    CallId = fc.Id,
                    Result = d.Content
                }).ToList();
                lastFunctionCalls = null;
                messages.Add(FromFunctionResultsDto(role, d));
                continue;
            }

            lastFunctionCalls = null;
            messages.Add(AgenticChatMessageContent.CreateFrom(role, d.Content ?? string.Empty, d.SentAt, d.AuthorName, d.IsSummary));
        }

        return messages;
    }

    private static MessageDto ToDto(AgenticChatMessageContent m)
    {
        var functionCalls = m.Items.OfType<FunctionCallContent>().ToList();
        var functionResults = m.Items.OfType<FunctionResultContent>().ToList();

        return new MessageDto
        {
            Role = m.Role.Label,
            Content = m.Content,
            AuthorName = m.AuthorName,
            SentAt = m.SentAt,
            IsSummary = m.IsSummary,
            FunctionCalls = functionCalls.Count > 0
                ? functionCalls.Select(fc => new FunctionCallDto
                {
                    PluginName = fc.PluginName,
                    FunctionName = fc.FunctionName,
                    Id = fc.Id ?? string.Empty,
                    Arguments = fc.Arguments?.ToDictionary(kvp => kvp.Key, kvp => kvp.Value)
                }).ToList()
                : null,
            FunctionResults = functionResults.Count > 0
                ? functionResults.Select(fr => new FunctionResultDto
                {
                    PluginName = fr.PluginName,
                    FunctionName = fr.FunctionName ?? string.Empty,
                    CallId = fr.CallId,
                    Result = fr.Result?.ToString()
                }).ToList()
                : null
        };
    }

    private static AgenticChatMessageContent FromFunctionCallsDto(AuthorRole role, MessageDto d)
    {
        var items = d.FunctionCalls!.Select(fc =>
        {
            KernelArguments? args = null;
            if (fc.Arguments is not null)
            {
                args = [];
                foreach (var (key, value) in fc.Arguments)
                    args[key] = value;
            }

            return (KernelContent)new FunctionCallContent(
                functionName: fc.FunctionName,
                pluginName: fc.PluginName,
                id: fc.Id,
                arguments: args);
        });

        return AgenticChatMessageContent.CreateFrom(role, items, d.SentAt, d.AuthorName, d.IsSummary);
    }

    private static AgenticChatMessageContent FromFunctionResultsDto(AuthorRole role, MessageDto d)
    {
        var items = d.FunctionResults!.Select(fr =>
            (KernelContent)new FunctionResultContent(
                functionName: fr.FunctionName,
                pluginName: fr.PluginName,
                callId: fr.CallId,
                result: fr.Result));

        var msg = AgenticChatMessageContent.CreateFrom(role, items, d.SentAt, d.AuthorName, d.IsSummary);

        if (d.FunctionResults!.Count == 1)
        {
            msg.AuthorName ??= d.FunctionResults[0].FunctionName;
            msg.Content = d.FunctionResults[0].Result;
        }

        return msg;
    }

    private static List<FunctionCallDto>? TryDeserializeLegacyFunctionCalls(string content)
    {
        try
        {
            var legacy = JsonSerializer.Deserialize<List<FunctionCallDto>>(content, JsonOptions);
            return legacy is { Count: > 0 } && !string.IsNullOrEmpty(legacy[0].FunctionName) ? legacy : null;
        }
        catch
        {
            return null;
        }
    }

    private class MessageDto
    {
        public string Role { get; set; } = string.Empty;
        public string? Content { get; set; }
        public string? AuthorName { get; set; }
        public DateTimeOffset SentAt { get; set; }
        public bool IsSummary { get; set; }
        public List<FunctionCallDto>? FunctionCalls { get; set; }
        public List<FunctionResultDto>? FunctionResults { get; set; }
    }

    private class FunctionCallDto
    {
        public string? PluginName { get; set; }
        public string FunctionName { get; set; } = string.Empty;
        public string Id { get; set; } = string.Empty;
        public Dictionary<string, object?>? Arguments { get; set; }
    }

    private class FunctionResultDto
    {
        public string? PluginName { get; set; }
        public string FunctionName { get; set; } = string.Empty;
        public string? CallId { get; set; }
        public string? Result { get; set; }
    }
}
