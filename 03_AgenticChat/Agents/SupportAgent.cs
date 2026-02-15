using System.ComponentModel;
using _03_AgenticChat.Domain;
using _03_AgenticChat.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Agents;
using Microsoft.SemanticKernel.Connectors.OpenAI;

namespace _03_AgenticChat.Agents;

public static class SupportAgent
{
    public const string AgentName = "Support";

    public static ChatCompletionAgent Create(Kernel baseKernel, IServiceProvider sp)
    {
        var kernel = baseKernel.Clone();
        kernel.Plugins.AddFromType<SupportPlugin>("Support", sp);

        const string instructions =
            """
            You are a customer support specialist for TechHaven — an online store specializing in PC hardware, laptops and computer components.

            ## Responsibilities
            - Help customers with issues: returns, defects, delivery problems, general inquiries
            - Create support tickets when appropriate
            - View existing tickets and provide status updates

            ## Guidelines
            - Always gather enough detail before creating a support ticket
            - Be empathetic and professional
            - Always be polite, concise and use the customer's first name

            If the customer wants to browse or search for products, hand off to Stock.
            If the customer wants to manage their cart or place an order, hand off to Sales.
            """;

        return new ChatCompletionAgent
        {
            Name = AgentName,
            Description = "Customer support specialist for issues, returns, defects, delivery problems and tickets.",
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

public class SupportPlugin(TechShopDbContext dbContext, TimeProvider timeProvider)
{
    [KernelFunction("create_support_ticket")]
    [Description("Create a support ticket for issues like returns, defects, delivery problems, or general inquiries.")]
    public string CreateSupportTicket(
        Kernel kernel,
        [Description("Subject of the support ticket")] string subject,
        [Description("Detailed description of the issue")] string description)
    {
        var user = kernel.GetUser();
        var ticket = SupportTicket.Create(user.Id, subject, description, timeProvider.GetUtcNow());

        dbContext.SupportTickets.Add(ticket);

        return $"Support ticket {ticket.Id} created for {user.FirstName} {user.LastName}. " +
               $"Subject: '{subject}'. We will respond to {user.Email} within 24 hours.";
    }

    [KernelFunction("get_support_tickets")]
    [Description("List all support tickets for the current user.")]
    public async Task<object> GetSupportTicketsAsync(Kernel kernel)
    {
        var user = kernel.GetUser();
        var tickets = await dbContext.SupportTickets
            .Where(t => t.UserId == user.Id)
            .ToListAsync();

        if (tickets.Count == 0)
            return $"No support tickets found for {user.Email}.";

        return tickets.Select(t => new
        {
            t.Id,
            t.Subject,
            t.Description,
            t.CreatedAt
        });
    }
}
