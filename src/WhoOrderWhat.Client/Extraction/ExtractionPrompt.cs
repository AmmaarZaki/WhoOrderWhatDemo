using System.Text;
using System.Text.Json;
using WhoOrderWhat.Shared.Exceptions;
using WhoOrderWhat.Shared.Helpers;
using WhoOrderWhat.Shared.Ollama.Qwen3.Models.Extracted;
using WhoOrderWhat.Shared.Orders.Models;

namespace WhoOrderWhat.Client.Extraction;

/// <summary>The prompt and reply format, shared so every provider is asked exactly the same thing.</summary>
internal static class ExtractionPrompt
{
    public static readonly string System =
        PromptLoader.LoadPrompt("WhoOrderWhat.Shared.Orders.Prompts.extractOrder.txt");

    public static readonly object Schema = new
    {
        type = "object",
        additionalProperties = false,
        properties = new
        {
            customer_name = new { type = new[] { "string", "null" } },
            products = new
            {
                type = "array",
                items = new
                {
                    type = "object",
                    additionalProperties = false,
                    properties = new
                    {
                        product_name = new { type = "string" },
                        quantity = new { type = new[] { "integer", "null" } },
                        delivery_date = new { type = new[] { "string", "null" } }
                    },
                    required = new[] { "product_name", "quantity", "delivery_date" }
                }
            },
            solutions = new
            {
                type = "array",
                items = new
                {
                    type = "object",
                    additionalProperties = false,
                    properties = new
                    {
                        solution_name = new { type = "string" },
                        delivery_date = new { type = new[] { "string", "null" } },
                        delivery_time = new { type = new[] { "string", "null" } }
                    },
                    required = new[] { "solution_name", "delivery_date", "delivery_time" }
                }
            },
            note = new { type = new[] { "string", "null" } }
        },
        required = new[] { "customer_name", "products", "solutions", "note" }
    };

    public static object[] MessagesFor(ExtractOrderModel model) =>
    [
        new { role = "system", content = System },
        new { role = "user", content = BuildUserMessage(model) }
    ];

    public static ExtractedOrderModel ParseReply(string? content)
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(content) &&
                JsonSerializer.Deserialize<ExtractedOrderModel>(content) is { } order)
                return order;
        }
        catch (JsonException)
        {
            // Cut off by the reply limit, or not JSON at all: reported below like an empty reply.
        }

        throw new BadRequestException("The AI couldn't turn that message into an order. Try rewording it.");
    }

    private static string BuildUserMessage(ExtractOrderModel model)
    {
        var builder = new StringBuilder();

        AppendKnownList(builder, "KNOWN CUSTOMERS", model.KnownCustomers);
        AppendKnownList(builder, "KNOWN PRODUCTS", model.KnownProducts);
        AppendKnownList(builder, "KNOWN SOLUTIONS", model.KnownSolutions);

        builder.AppendLine("CONVERSATION:");
        builder.Append(model.ConversationText);

        return builder.ToString();
    }

    private static void AppendKnownList(StringBuilder builder, string title, List<string> names)
    {
        builder.Append(title).AppendLine(":");

        if (names.Count == 0)
        {
            builder.AppendLine("(none)");
        }
        else
        {
            foreach (var name in names)
            {
                builder.Append("- ").AppendLine(name);
            }
        }

        builder.AppendLine();
    }
}
