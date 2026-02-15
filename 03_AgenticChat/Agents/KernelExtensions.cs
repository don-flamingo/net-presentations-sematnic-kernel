using _03_AgenticChat.Domain;
using Microsoft.SemanticKernel;

namespace _03_AgenticChat.Agents;

public static class KernelExtensions
{
    public static User GetUser(this Kernel kernel) =>
        kernel.Data.TryGetValue(KernelDataKeys.User, out var value) && value is User user
            ? user
            : throw new InvalidOperationException("User not found in Kernel.Data. Set it before invoking plugin functions.");
}
