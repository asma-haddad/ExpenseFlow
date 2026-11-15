using System.Net;
using Microsoft.AspNetCore.Mvc;

namespace ExpenseFlow.Api.Middleware;

public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            // Exception messages can contain submitted credentials or database values.
            _logger.LogError("Unhandled {ExceptionType} for {Method} {Path}. Stack: {StackTrace}",
                ex.GetType().FullName, context.Request.Method, context.Request.Path, ex.StackTrace);

            if (context.Response.HasStarted)
                throw;

            context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
            context.Response.ContentType = "application/problem+json";

            await context.Response.WriteAsJsonAsync(new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = "Unexpected error",
                Detail = "An unexpected error occurred.",
                Instance = context.Request.Path,
                Extensions = { ["correlationId"] = context.TraceIdentifier }
            });
        }
    }
}
