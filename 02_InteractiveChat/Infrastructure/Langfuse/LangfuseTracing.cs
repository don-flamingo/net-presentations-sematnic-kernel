using System.Diagnostics;
using System.Text.Json;
using Microsoft.Extensions.AI;
using Microsoft.SemanticKernel.ChatCompletion;
using OpenAI.Chat;

namespace _02_InteractiveChat.Infrastructure.Langfuse;

public static class LangfuseTracing
{
    public const string Source = "UwGroup";

    private static readonly ActivitySource ActivitySource = new(Source);

    public static RootActivity Start(string operationName, Guid? sessionId = null, Guid? userId = null)
    {
        var rootActivity = ActivitySource.StartRootActivity(operationName, ActivityKind.Client);

        if (sessionId.HasValue)
            rootActivity.Activity!.SetTag("langfuse.session.id", sessionId);

        if (userId.HasValue)
            rootActivity.Activity!.SetTag("langfuse.user.id", userId);
        
        return rootActivity;
    }

    public static void Finish(
        string system,
        RootActivity rootActivity,
        IReadOnlyList<ChatMessageContent> responses)
    {
        var activity = rootActivity.Activity ?? throw new ArgumentNullException(nameof(rootActivity));

        activity.SetTag("name", "aiadapter");
        activity.SetTag("telemetry.sdk.name", "opentelemetry");
        activity.SetTag("gen_ai.system", system);
        activity.SetTag("gen_ai.operation.name", "chat");
        activity.SetTag("gen_ai.endpoint", "openai.chat.completions");
        activity.SetTag("llm.request.type", "chat");
        activity.SetStatus(ActivityStatusCode.Ok);
        
        // var result = responses[^1];
        // activity.SetTag("gen_ai.request.model", result.ModelId);
        //
        // if (result.InnerContent is ChatCompletion chatCompletion)
        // {
        //     activity.SetTag("gen_ai.response.finish_reason", chatCompletion.FinishReason);
        //     activity.SetTag("gen_ai.response.id", chatCompletion.Id);
        // }
    }

    public static void FinishStreaming(
        string system,
        RootActivity rootActivity,
        ChatHistory chatHistory,
        ChatResponseUpdate lastChatResponseUpdate)
    {
        var activity = rootActivity.Activity ?? throw new ArgumentNullException(nameof(rootActivity));

        activity.SetTag("name", "aiadapter");
        activity.SetTag("telemetry.sdk.name", "opentelemetry");

        activity.SetTag("gen_ai.system", system);
        activity.SetTag("gen_ai.operation.name", "chat.completions");
        activity.SetTag("gen_ai.endpoint", "openai.chat.completions");
        activity.SetTag("gen_ai.response.id", lastChatResponseUpdate.ResponseId);
        activity.SetTag("gen_ai.request.model", lastChatResponseUpdate.ModelId);
        activity.SetTag("gen_ai.response.finish_reason", lastChatResponseUpdate.FinishReason);

        var aiContent = lastChatResponseUpdate.Contents.FirstOrDefault();
        if (aiContent is UsageContent usageContent)
        {
            activity.SetTag("gen_ai.usage.input_tokens", usageContent.Details.InputTokenCount);
            activity.SetTag("gen_ai.usage.output_tokens", usageContent.Details.OutputTokenCount);
            var additionalCounts = usageContent.Details.AdditionalCounts;
            if (additionalCounts is not null)
            {
                if (additionalCounts.TryGetValue("InputTokenDetails.CachedTokenCount", out var cachedTokenCount))
                {
                    activity.SetTag("gen_ai.usage.cached_tokens", cachedTokenCount);
                }

                if (additionalCounts.TryGetValue("OutputTokenDetails.ReasoningTokenCount", out var reasoningTokenCount))
                {
                    activity.SetTag("gen_ai.usage.reasoning_tokens", reasoningTokenCount);
                }
            }
        }

        var input = chatHistory.Take(chatHistory.Count - 1);
        var output = chatHistory.Last();

        // Streaming is not supported in OpenAI responses https://github.com/openai/openai-dotnet/blob/main/docs/Observability.md#available-sources-and-meters
        // so we need to do it manually
        // https://github.com/openai/openai-dotnet/issues/653
        activity.AddTag(
            "gen_ai.input.messages",
            JsonSerializer.Serialize(input
                .Select(x => new
                {
                    role = x.Role.Label,
                    parts = new[] { new { type = "text", content = x.Content } },
                })
                .ToArray()));

        activity.AddTag(
            "gen_ai.output.messages",
            JsonSerializer.Serialize(new[]
            {
                new
                {
                    role = output.Role.Label,
                    parts = new[] { new { type = "text", content = output.Content } },
                    finish_reason = lastChatResponseUpdate.FinishReason,
                }
            }));
    }

    public static RootActivity StartAgenticOrchestration(string operationName)
    {
        return ActivitySource.StartRootActivity(operationName, ActivityKind.Server);
    }

    public static void FinishAgentOrchestration(RootActivity rootActivity)
    {
        const string operationName = "invoke_agent";

        var activity = rootActivity.Activity ?? throw new ArgumentNullException(nameof(rootActivity));

        activity.SetTag("gen_ai.operation.name", operationName);
    }
}
