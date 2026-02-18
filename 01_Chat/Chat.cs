using Microsoft.Extensions.Options;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;

namespace _01_Chat;

// 01 - TEXT
// public class Chat(IOptions<LlmOptions> options, Kernel kernel, IPromptExecutionSettingsFactory executionSettingsFactory)
// {
//     private readonly LlmOptions _options = options.Value;
//
//     public async Task RunAsync()
//     {
//         Console.WriteLine($"Model: {_options.ModelId}");
//         Console.WriteLine();
//
//         while (true)
//         {
//             Console.Write("You> ");
//
//             var executionSettings = executionSettingsFactory.Create();
//             // executionSettings.ModelId = _options.ModelId;
//             // executionSettings.ExtensionData["temperature"] = 0.7;
//             
//             var input = Console.ReadLine();
//
//             if (string.IsNullOrWhiteSpace(input) || input.Equals("exit", StringComparison.OrdinalIgnoreCase))
//                 break;
//
//             var result = await kernel.InvokePromptAsync(input, new KernelArguments(executionSettings));
//
//             Console.WriteLine($"AI> {result}");
//             Console.WriteLine();
//         }
//     }
// }

// 02 - STREAMING
// public class Chat(IOptions<LlmOptions> options, Kernel kernel, IPromptExecutionSettingsFactory executionSettingsFactory)
// {
//     private readonly LlmOptions _options = options.Value;
//
//     public async Task RunAsync()
//     {
//         Console.WriteLine($"Model: {_options.ModelId}");
//         Console.WriteLine();
//
//         while (true)
//         {
//             Console.Write("You> ");
//
//             var executionSettings = executionSettingsFactory.Create();
//             var input = Console.ReadLine();
//
//             if (string.IsNullOrWhiteSpace(input) || input.Equals("exit", StringComparison.OrdinalIgnoreCase))
//                 break;
//
//             Console.Write("AI> ");
//
//             await foreach (var chunk in kernel.InvokePromptStreamingAsync<string>(input, new KernelArguments(executionSettings)))
//             {
//                 Console.Write(chunk);
//             }
//
//             Console.WriteLine();
//             Console.WriteLine();
//         }
//     }
// }

// 03 - STRUCTURED OUTPUT
public class Chat(IOptions<LlmOptions> options, Kernel kernel, IPromptExecutionSettingsFactory executionSettingsFactory)
{
    private readonly LlmOptions _options = options.Value;

    public async Task RunAsync()
    {
        Console.WriteLine($"Model: {_options.ModelId}");
        Console.WriteLine();

        while (true)
        {
            Console.Write("You> ");

            var executionSettings = executionSettingsFactory.Create<WeatherInfo>();
            var input = Console.ReadLine();

            if (string.IsNullOrWhiteSpace(input) || input.Equals("exit", StringComparison.OrdinalIgnoreCase))
                break;

            Console.Write("AI> ");

            var result = await kernel.InvokePromptAsync(input, new KernelArguments(executionSettings));
            var info = System.Text.Json.JsonSerializer.Deserialize<WeatherInfo>(result.ToString());

            Console.WriteLine();
            Console.WriteLine();
        }
    }
}

public sealed record WeatherInfo(string City, double Temperature, string Summary, Geo Location);

public sealed record Geo(string Latitude, string Longitude);