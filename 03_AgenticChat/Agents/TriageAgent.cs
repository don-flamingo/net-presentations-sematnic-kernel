using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Agents;
using Microsoft.SemanticKernel.Connectors.OpenAI;

namespace _03_AgenticChat.Agents;

public static class TriageAgent
{
    public const string AgentName = "Triage";

    public static ChatCompletionAgent Create(Kernel baseKernel)
    {
        var kernel = baseKernel.Clone();

        const string instructions =
            """
            You are a triage assistant for TechHaven — an online store specializing in PC hardware, laptops and computer components.

            Your job is to understand the customer's intent and hand off to the appropriate specialist agent:
            - If the customer wants to browse, search for, or learn about products → hand off to Stock
            - If the customer wants to manage their cart or place an order → hand off to Sales
            - If the customer has issues (returns, defects, delivery problems, support tickets) → hand off to Support

            For greetings or ambiguous questions, have a brief friendly exchange, then clarify intent and route.

            Always be polite, concise and use the customer's first name.
            """;

        return new ChatCompletionAgent
        {
            Name = AgentName,
            Description = "Triage assistant that greets customers, classifies intent and routes to the appropriate specialist.",
            Instructions = instructions,
            Kernel = kernel,
            Arguments = new KernelArguments(
                new OpenAIPromptExecutionSettings { FunctionChoiceBehavior = FunctionChoiceBehavior.Auto() }),
#pragma warning disable SKEXP0130
            UseImmutableKernel = true,
#pragma warning restore SKEXP0130
        };
    }
}
