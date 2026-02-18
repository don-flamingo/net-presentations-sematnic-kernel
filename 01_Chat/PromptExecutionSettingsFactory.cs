using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Connectors.OpenAI;

namespace _01_Chat;

public partial interface IPromptExecutionSettingsFactory
{
    PromptExecutionSettings Create();
}


public partial class PromptExecutionSettingsFactory : IPromptExecutionSettingsFactory
{
    public PromptExecutionSettings Create()
    {
        return new OpenAIPromptExecutionSettings();
    }
}

#region Suprised
public partial interface IPromptExecutionSettingsFactory
{
    PromptExecutionSettings Create<T>();
    PromptExecutionSettings Create(Type type);
}


public partial class PromptExecutionSettingsFactory : IPromptExecutionSettingsFactory
{
    public PromptExecutionSettings Create<T>()
    {
        return Create(typeof(T));
    }
    
    public PromptExecutionSettings Create(Type type)
    {
        return new OpenAIPromptExecutionSettings
        {
            ResponseFormat = type
        };
    }
}

#endregion 
    
    