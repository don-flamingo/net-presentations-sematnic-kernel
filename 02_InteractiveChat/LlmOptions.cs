namespace _02_InteractiveChat;

public class LlmOptions
{
    public const string SectionName = "llm";

    public string ModelId { get; set; } = string.Empty;
    public string Endpoint { get; set; } = string.Empty;
    public string ApiKey { get; set; } = string.Empty;
}