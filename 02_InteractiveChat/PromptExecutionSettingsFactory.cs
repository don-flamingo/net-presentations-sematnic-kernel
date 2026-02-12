using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Connectors.OpenAI;

namespace _02_InteractiveChat;

public interface IPromptExecutionSettingsFactory
{
    PromptExecutionSettings Create();
}


public class PromptExecutionSettingsFactory : IPromptExecutionSettingsFactory
{
    public PromptExecutionSettings Create()
    {
        return new OpenAIPromptExecutionSettings
        {
            FunctionChoiceBehavior = FunctionChoiceBehavior.Auto()
        };
    }
}
