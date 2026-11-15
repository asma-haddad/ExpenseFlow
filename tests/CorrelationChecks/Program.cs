using System.Collections.Concurrent;
using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using ExpenseFlow.Api.Filters;
using ExpenseFlow.Api.Middleware;
using ExpenseFlow.Domain.Base;
using ExpenseFlow.Domain.Base.Dto;
using ExpenseFlow.Domain.Model.AuditLog;
using ExpenseFlow.Infrastructure.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Options;
using Serilog;
using Serilog.Core;
using Serilog.Events;

var sink = new CaptureSink();
var audits = new AuditCapture();
var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls("http://127.0.0.1:0");
builder.Host.UseSerilog((_, configuration) => configuration.MinimumLevel.Warning()
    .MinimumLevel.Override("Serilog.AspNetCore", Serilog.Events.LogEventLevel.Information)
    .Enrich.FromLogContext().WriteTo.Sink(sink));
builder.Services.AddControllers(o => o.Filters.Add<CorrelationIdResultFilter>());
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<AuditScope>();
builder.Services.AddDbContext<AppDbContext>(o => o.UseNpgsql("Host=localhost;Database=unused")
    .AddInterceptors(audits));
builder.Services.AddAuthentication("probe").AddScheme<AuthenticationSchemeOptions, ProbeAuth>("probe", _ => { });
builder.Services.AddAuthorization();
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.AllowAnyOrigin().AllowAnyMethod()
    .AllowAnyHeader().WithExposedHeaders(CorrelationIdMiddleware.HeaderName)));
await using var app = builder.Build();
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseSerilogRequestLogging();
app.UseMiddleware<AuditLogMiddleware>();
app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseRouting();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapGet("/limited", (HttpContext c) => { c.Response.StatusCode = 429; });
await app.StartAsync();
using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
var ids = new ConcurrentBag<string>();
foreach (var path in new[] { "ok", "page", "error", "domain", "validation", "empty", "array", "file", "jsonfile", "private", "forbidden", "audit", "audit-error", "limited", "missing" })
{
    using var request = new HttpRequestMessage(path == "validation" ? HttpMethod.Post : HttpMethod.Get,
        path is "limited" or "missing" ? "/" + path : "/probe/" + path);
    request.Headers.Add("Origin", "https://frontend.example");
    request.Headers.Add("X-Correlation-ID", "untrusted-client-id");
    request.Headers.Add("Cookie", "secret-cookie");
    if (path == "forbidden") request.Headers.Add("Authorization", "Bearer secret-token");
    if (path == "validation") request.Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json");
    using var response = await client.SendAsync(request);
    var body = await response.Content.ReadAsStringAsync();
    var id = response.Headers.GetValues("X-Correlation-ID").Single();
    Check(id != "untrusted-client-id", "server-owned ID");
    ids.Add(id);
    Check(response.Headers.GetValues("Access-Control-Expose-Headers").Contains("X-Correlation-ID"), "CORS exposure");
    var status = path switch { "error" or "domain" or "audit-error" => 500, "validation" => 400,
        "empty" => 204, "private" => 401, "forbidden" => 403, "limited" => 429, "missing" => 404, _ => 200 };
    Check((int)response.StatusCode == status, path + " status");
    if (path is "ok" or "page" or "error" or "domain" or "validation" or "audit" or "audit-error")
    {
        using var json = JsonDocument.Parse(body);
        Check(json.RootElement.GetProperty("correlationId").GetString() == id, path + " JSON/header ID");
        Check(json.RootElement.EnumerateObject().Count(p => p.Name == "correlationId") == 1, "no double correlation");
        if (path == "page")
        {
            Check(json.RootElement.GetProperty("pageNumber").GetInt32() == 2, "pagination");
            Check(json.RootElement.GetProperty("data")[0].GetInt32() == 7, "data shape");
        }
        if (path == "validation") Check(json.RootElement.TryGetProperty("errors", out _), "validation errors preserved");
    }
    if (path == "file") Check((await response.Content.ReadAsByteArrayAsync()).SequenceEqual(new byte[] { 0, 255, 1, 2 }), "file bytes");
    if (path == "jsonfile") Check(body == "{\"download\":true}", "JSON download bytes");
    if (path == "array") Check(body == "[1,2]", "array shape");
    if (path is "empty" or "private" or "forbidden" or "limited" or "missing") Check(body.Length == 0, "empty body");
    Console.WriteLine($"PASS {path}: {status}, ID={id}");
}
await Task.WhenAll(Enumerable.Range(0, 12).Select(async _ =>
{
    using var response = await client.GetAsync("/probe/ok");
    var id = response.Headers.GetValues("X-Correlation-ID").Single();
    using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
    Check(id == json.RootElement.GetProperty("correlationId").GetString(), "concurrent request isolation");
    ids.Add(id);
}));
await app.StopAsync();
Check(ids.Distinct().Count() == ids.Count, "unique request IDs");
foreach (var id in ids)
    Check(sink.Events.Any(e => e.Properties.TryGetValue("CorrelationId", out var p) && (p as ScalarValue)?.Value?.ToString() == id), "technical log ID " + id);
Check(audits.Logs.Count == 2, "success and failure audit saves");
foreach (var audit in audits.Logs)
{
    Check(ids.Contains(audit.CorrelationId), "audit/header ID");
    Check(audit.EntityPropertyChanges.Single().NewValue == "[REDACTED]", "audit credential redaction");
    Check(audit.BodyParameters == null && audit.QueryParameters == null, "no raw payload logging");
}
Check(audits.Logs.Any(a => a.ResponseStatus == "500"), "error audit status");
var logged = string.Join("\n", sink.Events.Select(e => e.RenderMessage())) + JsonSerializer.Serialize(audits.Logs);
Check(!logged.Contains("secret-"), "no credentials in captured logs");
Console.WriteLine("PASS all checks, including concurrency, audit persistence interception and credential exclusion.");

static void Check(bool condition, string message) { if (!condition) throw new Exception("FAILED: " + message); }

public class CaptureSink : ILogEventSink
{
    public ConcurrentBag<LogEvent> Events { get; } = new();
    public void Emit(LogEvent logEvent) => Events.Add(logEvent);
}
public class AuditCapture : SaveChangesInterceptor
{
    public ConcurrentBag<AuditLog> Logs { get; } = new();
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData,
        InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        foreach (var e in eventData.Context.ChangeTracker.Entries<AuditLog>()) Logs.Add(e.Entity);
        return ValueTask.FromResult(InterceptionResult<int>.SuppressWithResult(1));
    }
}
public class ProbeAuth(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    protected override Task<AuthenticateResult> HandleAuthenticateAsync() => Task.FromResult(
        Request.Headers.ContainsKey("Authorization")
            ? AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(new ClaimsIdentity(
                new[] { new Claim(ClaimTypes.Name, "probe") }, "probe")), "probe"))
            : AuthenticateResult.NoResult());
}
[ApiController, Route("probe")]
public class ProbeController(AuditScope audit) : ControllerBase
{
    [HttpGet("ok")] public IActionResult OkResult() => Result<object>.Success(new { value = 42 }).GetResult();
    [HttpGet("page")] public IActionResult Page() => Result<GetAllDataResponse<int>>.Success(new()
        { PageNumber = 2, TotalPages = 3, TotalDataCount = 3, Data = new() { 7 } }).GetResult();
    [HttpGet("empty")] public IActionResult Empty() => new Result().GetResult();
    [HttpGet("array")] public IActionResult ArrayResult() => Result<int[]>.Success(new[] { 1, 2 }).GetResult();
    [HttpGet("error")] public IActionResult Error() => throw new Exception("secret-password");
    [HttpGet("domain")] public IActionResult Domain() => new Result(ExpenseFlow.Domain.Shared.Enum.ResultStatus.NotFound).GetResult();
    [HttpPost("validation")] public IActionResult Validation(Input input) => Ok(input);
    [HttpGet("file")] public IActionResult Download() => File(new byte[] { 0, 255, 1, 2 }, "application/octet-stream", "test.bin");
    [HttpGet("jsonfile")] public IActionResult JsonDownload() => File(System.Text.Encoding.UTF8.GetBytes("{\"download\":true}"), "application/json", "test.json");
    [Authorize, HttpGet("private")] public IActionResult Private() => Ok();
    [Authorize(Roles = "admin"), HttpGet("forbidden")] public IActionResult ForbiddenResult() => Ok();
    [HttpGet("audit"), HttpGet("audit-error")] public IActionResult Audit()
    {
        audit.Logs.Add(new AuditLog { EntityPropertyChanges = new List<EntityPropertyChangeModel>
            { new() { PropertyName = "AccessToken", OriginalValue = "secret-old", NewValue = "secret-token" } } });
        if (Request.Path.Value.EndsWith("audit-error")) throw new Exception("secret-password");
        return Ok(new { saved = true });
    }
    public class Input { [Required] public string Name { get; set; } }
}
