using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Options;

namespace ExpenseFlow.Api.Filters;

// Always-run includes automatic model validation and MVC short-circuit results.
public sealed class CorrelationIdResultFilter(IOptions<JsonOptions> options) : IAlwaysRunResultFilter
{
    public void OnResultExecuting(ResultExecutingContext context)
    {
        switch (context.Result)
        {
            case JsonResult json:
                json.Value = AddCorrelationId(json.Value, context.HttpContext,
                    json.SerializerSettings as JsonSerializerOptions ?? options.Value.JsonSerializerOptions);
                break;
            case ObjectResult result:
                if (result.Value is ProblemDetails problem)
                {
                    problem.Extensions["correlationId"] = context.HttpContext.TraceIdentifier;
                }
                else if (result.ContentTypes.Count == 0 || result.ContentTypes.All(c =>
                    c.Contains("json", StringComparison.OrdinalIgnoreCase)))
                {
                    var value = AddCorrelationId(result.Value, context.HttpContext, options.Value.JsonSerializerOptions);
                    if (!ReferenceEquals(value, result.Value))
                    {
                        result.Value = value;
                        result.DeclaredType = null;
                    }
                }
                break;
        }
    }

    private static object AddCorrelationId(object value, HttpContext context, JsonSerializerOptions options)
    {
        if (value is null || value is string) return value;
        var node = JsonSerializer.SerializeToNode(value, value.GetType(), options);
        // Arrays, scalars and null retain their existing wire format; use the header.
        if (node is not JsonObject json) return value;
        json["correlationId"] = context.TraceIdentifier;
        return json;
    }

    public void OnResultExecuted(ResultExecutedContext context) { }
}
