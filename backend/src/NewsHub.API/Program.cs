using Microsoft.AspNetCore.HttpOverrides;
using NewsHub.API;
using NewsHub.API.Extensions;
using NewsHub.API.Middleware;
using NewsHub.API.Services;
using NewsHub.Application;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Infrastructure;
using NewsHub.Infrastructure.Persistence;

// Tự động load file .env nếu có ở thư mục gốc hoặc backend (Local Dev)
var aspnetEnv = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT");
if (string.IsNullOrEmpty(aspnetEnv) || string.Equals(aspnetEnv, "Development", StringComparison.OrdinalIgnoreCase))
{
    DotEnvLoader.Load();
}

var builder = WebApplication.CreateBuilder(args);

// Dynamic PORT binding cho Cloud Hosts (Render cấp động qua biến môi trường PORT)
var port = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrEmpty(port))
{
    builder.WebHost.UseUrls($"http://*:{port}");
}

// Exception Handling
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddProblemDetails();

// Application & Infrastructure Layers
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<ICorrelationIdProvider, CorrelationIdProvider>();
builder.Services.AddScoped<ICurrentUser, HttpCurrentUser>();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// Web Features (CORS, Authentication, SignalR, Health Checks, OpenAPI, Hangfire, Controllers)
builder.Services.AddControllers();
builder.Services.AddCorsPolicy(builder.Configuration, builder.Environment.IsDevelopment());
builder.Services.AddJwtAuthentication(builder.Configuration, builder.Environment.IsDevelopment());
builder.Services.AddSignalRServices();
var seedSynthetic = args.Contains("--seed-synthetic", StringComparer.OrdinalIgnoreCase);
if (seedSynthetic && !builder.Environment.IsDevelopment())
{
    throw new InvalidOperationException("--seed-synthetic yêu cầu môi trường Development.");
}

var seedDevelopment = builder.Environment.IsDevelopment() &&
    args.Contains("--seed-only", StringComparer.OrdinalIgnoreCase);
var isSeedCliMode =
    seedSynthetic || seedDevelopment ||
    args.Contains("--seed-admin-only", StringComparer.OrdinalIgnoreCase);

builder.Services.AddAppHealthChecks(builder.Configuration);
builder.Services.AddHangfireServices(builder.Configuration, startServer: !isSeedCliMode);
builder.Services.AddAppRateLimiter();
builder.Services.AddOpenApi();

var app = builder.Build();

if (seedSynthetic || seedDevelopment)
{
    var regenerateEmbeddings = args.Contains("--reseed-embeddings", StringComparer.OrdinalIgnoreCase);
    var skipEmbeddings = args.Contains("--skip-embeddings", StringComparer.OrdinalIgnoreCase);
    await DevelopmentDataSeeder.SeedAsync(app.Services, regenerateEmbeddings, syntheticMode: seedSynthetic, skipEmbeddings: skipEmbeddings);
    if (!seedSynthetic && args.Contains("--verify-search", StringComparer.OrdinalIgnoreCase))
    {
        await DevelopmentDataSeeder.VerifyHybridSearchAsync(app.Services);
    }
    return;
}

if (args.Contains("--seed-admin-only", StringComparer.OrdinalIgnoreCase))
{
    await DevelopmentDataSeeder.EnsureAdminUserAsync(app.Services, app.Configuration);
    return;
}

try
{
    await DevelopmentDataSeeder.EnsureAdminUserAsync(app.Services, app.Configuration);
}
catch (Exception ex)
{
    app.Logger.LogWarning(ex, "Không thể đồng bộ tài khoản AdminSeed khi khởi động ứng dụng.");
}

// Forwarded Headers cho môi trường Reverse Proxy Cloud (Render / Cloudflare)
var forwardedHeadersOptions = new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto,
    ForwardLimit = 1
};
if (!app.Environment.IsDevelopment())
{
#pragma warning disable ASPDEPR005
    forwardedHeadersOptions.KnownNetworks.Clear();
#pragma warning restore ASPDEPR005
    forwardedHeadersOptions.KnownProxies.Clear();
}
app.UseForwardedHeaders(forwardedHeadersOptions);

// Bảo vệ trình duyệt với các Security Headers chuẩn cho API & HTML OpenGraph
app.Use(async (context, next) =>
{
    context.Response.Headers.TryAdd("X-Content-Type-Options", "nosniff");
    context.Response.Headers.TryAdd("X-Frame-Options", "DENY");
    context.Response.Headers.TryAdd("Referrer-Policy", "strict-origin-when-cross-origin");
    await next();
});

// Middleware Pipeline (thứ tự quan trọng)
// Exception handler đứng đầu để bắt lỗi toàn bộ pipeline bên dưới
app.UseExceptionHandler();

if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("EnableOpenApi"))
{
    app.MapOpenApi();
}

if (!string.Equals(Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER"), "true", StringComparison.OrdinalIgnoreCase))
{
    app.UseHttpsRedirection();
}

// CORS đứng trước Auth và Endpoint mapping để phản hồi sớm preflight OPTIONS
app.UseCorsPolicy();

// Authentication & Authorization
app.UseAuthentication();
app.UseAuthorization();

// Hangfire Dashboard & Recurring Jobs
app.UseHangfireDashboardCustom(app.Configuration);
app.UseHangfireRecurringJobs();

// Rate Limiting
app.UseRateLimiter();

// Endpoints & SignalR Hubs
app.MapControllers();
app.MapSignalRHubs();
app.MapAppHealthChecks();

app.Run();
