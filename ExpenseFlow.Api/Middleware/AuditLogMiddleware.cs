using ExpenseFlow.Domain.Model.AuditLog;
using ExpenseFlow.Infrastructure.Data;
using Newtonsoft.Json;
using System.Diagnostics;

namespace ExpenseFlow.Api.Middleware;

public class AuditLogMiddleware(RequestDelegate next, ILogger<AuditLogMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context, AuditScope auditScope, AppDbContext dataContext)
    {
        if (context.Request.Path.StartsWithSegments("/swagger") ||
            context.Request.Path.StartsWithSegments("/favicon.ico"))
        {
            await next(context);
            return;
        }

        var stopwatch = Stopwatch.StartNew();
        var executionTime = DateTime.UtcNow;
        var correlationId = context.TraceIdentifier;

        // No response buffering: file downloads and streaming responses pass through unchanged.
        try
        {
            await next(context);
        }
        finally
        {
            stopwatch.Stop();
            foreach (var auditLog in auditScope.Logs)
            {
                auditLog.CorrelationId = correlationId;
                try
                {
                    var forwardedHeader = context.Request.Headers["X-Forwarded-For"].FirstOrDefault();
                    auditLog.ClientIpAddress = string.IsNullOrEmpty(forwardedHeader)
                        ? context.Connection.RemoteIpAddress?.ToString()
                        : forwardedHeader.Split(',')[0];
                    auditLog.BrowserInfo = context.Request.Headers["User-Agent"].ToString();
                    auditLog.MachineName = Environment.MachineName;
                    auditLog.MachineVersion = Environment.Version.ToString();
                    auditLog.MachineOsVersion = Environment.OSVersion.ToString();
                    var routeData = context.GetRouteData();
                    auditLog.ServiceName = routeData?.Values["controller"]?.ToString();
                    auditLog.MethodName = routeData?.Values["action"]?.ToString();
                    auditLog.HttpMethod = context.Request.Method;
                    auditLog.RequestUrl = $"{context.Request.Scheme}://{context.Request.Host}{context.Request.Path}";
                    auditLog.ResponseStatus = context.Response.StatusCode.ToString();
                    auditLog.ExecutionTime = executionTime;
                    auditLog.ExecutionDuration = stopwatch.ElapsedMilliseconds.ToString();

                    // Allow only metadata; credentials may occur in headers, query strings,
                    // arbitrary bodies, or validation messages that echo submitted values.
                    auditLog.RequestHeaders = JsonConvert.SerializeObject(context.Request.Headers
                        .Where(h => h.Key.Equals("Content-Type", StringComparison.OrdinalIgnoreCase)
                            || h.Key.Equals("Content-Length", StringComparison.OrdinalIgnoreCase))
                        .ToDictionary(h => h.Key, h => h.Value.ToString()));
                    auditLog.QueryParameters = null;
                    auditLog.BodyParameters = null;
                    auditLog.Exception = context.Response.StatusCode >= 400
                        ? $"HTTP {context.Response.StatusCode}; CorrelationId={correlationId}" : null;
                    foreach (var change in auditLog.EntityPropertyChanges.Where(c => IsSensitive(c.PropertyName)))
                    {
                        change.OriginalValue = "[REDACTED]";
                        change.NewValue = "[REDACTED]";
                    }

                    dataContext.AuditLog.Add(auditLog);
                    await dataContext.SaveChangesAuditLogAsync();
                }
                catch (Exception ex)
                {
                    logger.LogError("Failed to save audit log ({ExceptionType})", ex.GetType().FullName);
                }
            }
        }
    }

    private static bool IsSensitive(string name) =>
        new[] { "password", "passwd", "pwd", "token", "cookie", "secret", "authorization", "apikey", "credential" }
            .Any(part => name?.Replace("_", "").Replace("-", "")
                .Contains(part, StringComparison.OrdinalIgnoreCase) == true);
}
