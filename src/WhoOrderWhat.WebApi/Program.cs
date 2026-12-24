using System.Net.Http.Headers;
using WhoOrderWhat.Client.Ollama.Qwen3.Clients;
using WhoOrderWhat.Client.OpenRouter;
using WhoOrderWhat.Client.Turnstile;
using WhoOrderWhat.DataAccess;
using WhoOrderWhat.Repository;
using WhoOrderWhat.Service;
using WhoOrderWhat.Shared.Extraction;
using WhoOrderWhat.Shared.Extraction.Interfaces;
using WhoOrderWhat.Shared.Ollama;
using WhoOrderWhat.Shared.Time;
using WhoOrderWhat.Shared.Turnstile;
using WhoOrderWhat.Shared.Usage;
using WhoOrderWhat.Shared.Workspaces;
using WhoOrderWhat.Shared.Workspaces.Interfaces;
using WhoOrderWhat.WebApi.Infrastructure;
using WhoOrderWhat.WebApi.Workspaces;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
var configuration = builder.Configuration;

// Every request is a small JSON document, so refuse anything bigger before reading it.
builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = 64 * 1024);

builder.Services.AddControllers();
builder.Services.AddServices();
builder.Services.AddRepository();

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IVisitorClock, VisitorClock>();
builder.Services.AddScoped<CurrentWorkspace>();
builder.Services.AddScoped<ICurrentWorkspace>(provider => provider.GetRequiredService<CurrentWorkspace>());
builder.Services.Configure<WorkspaceSettings>(configuration.GetSection("Workspaces"));
builder.Services.AddHostedService<WorkspacePurgeService>();

// Abuse protection: short-term rate limits, a bot check, and daily AI caps.
builder.Services.AddDemoRateLimits();
builder.Services.AddScoped<ExtractionGateFilter>();
builder.Services.Configure<UsageSettings>(configuration.GetSection("Usage"));
builder.Services.Configure<TurnstileSettings>(configuration.GetSection("Turnstile"));
builder.Services.AddHttpClient<ITurnstileClient, TurnstileClient>(client =>
{
    client.BaseAddress = new Uri("https://challenges.cloudflare.com/");
    client.Timeout = TimeSpan.FromSeconds(10);
});

var extractionSettings = configuration.GetSection("Extraction").Get<ExtractionSettings>() ?? new ExtractionSettings();
var openRouterSettings = configuration.GetSection("OpenRouter").Get<OpenRouterSettings>() ?? new OpenRouterSettings();
if (extractionSettings.Provider == ExtractionProvider.OpenRouter)
{
    builder.Services.Configure<OpenRouterSettings>(configuration.GetSection("OpenRouter"));
    builder.Services.AddHttpClient<IExtractionClient, OpenRouterClient>(client =>
    {
        client.BaseAddress = new Uri(openRouterSettings.BaseUrl);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", openRouterSettings.ApiKey);
        client.Timeout = TimeSpan.FromSeconds(60);
    });
}
else
{
    var ollamaSettings = configuration.GetSection("OllamaApi").Get<OllamaSettings>() ?? new OllamaSettings();
    builder.Services.Configure<OllamaSettings>(configuration.GetSection("OllamaApi"));
    builder.Services.AddHttpClient<IExtractionClient, OllamaClient>(client =>
    {
        client.BaseAddress = new Uri(ollamaSettings.BaseUrl);
        // Loading the model from cold can take a couple of minutes on a laptop.
        client.Timeout = TimeSpan.FromMinutes(5);
    });
}

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

if (!builder.Environment.IsDevelopment())
{
    // Never run in public with a protection silently switched off.
    var turnstile = configuration.GetSection("Turnstile").Get<TurnstileSettings>() ?? new TurnstileSettings();
    if (!turnstile.IsConfigured)
        throw new InvalidOperationException("Turnstile:SiteKey and Turnstile:SecretKey are required outside development.");
    if (string.IsNullOrEmpty(configuration["Usage:IpHashKey"]))
        throw new InvalidOperationException("Usage:IpHashKey is required outside development.");
    if (extractionSettings.Provider == ExtractionProvider.OpenRouter && openRouterSettings.ApiKey.Length == 0)
        throw new InvalidOperationException("OpenRouter:ApiKey is required when Extraction:Provider is OpenRouter.");

    // The hosting platform's proxy ends TLS and appends the real client address, so trust exactly
    // one hop: earlier X-Forwarded-For entries come from the caller and can be faked.
    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        options.ForwardLimit = 1;
        options.KnownIPNetworks.Clear();
        options.KnownProxies.Clear();
    });
}

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
}

if (!app.Environment.IsDevelopment())
{
    app.UseForwardedHeaders();
    app.UseHsts();
}

app.UseExceptionHandler();
app.Use((context, next) =>
{
    var headers = context.Response.Headers;
    headers.XContentTypeOptions = "nosniff";
    headers.ContentSecurityPolicy = "frame-ancestors 'none'; base-uri 'self'; object-src 'none'";
    headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    return next(context);
});
// In production the built Angular app is in wwwroot; in development `ng serve` hosts it instead.
app.UseDefaultFiles();
app.UseStaticFiles(new StaticFileOptions
{
    // Scripts and styles have a hash in their name, so they never change; index.html points at the current ones.
    OnPrepareResponse = file => file.Context.Response.Headers.CacheControl =
        Path.GetExtension(file.File.Name) is ".js" or ".css" ? "public, max-age=31536000, immutable" : "no-cache"
});
app.UseSwagger();
app.UseSwaggerUI();
app.UseRouting();
// The rate limiter needs to know whether the visitor already has a workspace.
app.UseMiddleware<WorkspaceMiddleware>();
app.UseRateLimiter();
app.MapControllers();
app.MapFallback("/api/{**path}", () => Results.NotFound());
// Angular handles its own routes, such as /orders.
app.MapFallbackToFile("index.html", new StaticFileOptions
{
    OnPrepareResponse = file => file.Context.Response.Headers.CacheControl = "no-cache"
});

app.Run();
