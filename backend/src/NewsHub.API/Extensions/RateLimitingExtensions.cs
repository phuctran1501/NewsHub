namespace NewsHub.API.Extensions;

using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Application.Common.Models;

public static class RateLimitingExtensions
{
    public const string LoginPolicy = "login-policy";
    public const string RegisterPolicy = "register-policy";
    public const string MediaUploadPolicy = "media-upload-policy";
    public const string ArticleWritePolicy = "article-write-policy";
    public const string PublicSearchPolicy = "public-search-policy";
    public const string AiCategorizePolicy = "ai-categorize-policy";
    public const string AiSearchPolicy = "ai-search-policy";
    public const string AiRegenerateSummaryPolicy = "ai-regenerate-summary-policy";
    public const string CommentCreatePolicy = "comment-create-policy";

    public static IServiceCollection AddAppRateLimiter(this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = async (context, cancellationToken) =>
            {
                context.HttpContext.Response.ContentType = "application/json; charset=utf-8";
                var correlationIdProvider = context.HttpContext.RequestServices.GetService<ICorrelationIdProvider>();
                var correlationId = correlationIdProvider?.GetCorrelationId() ?? context.HttpContext.TraceIdentifier;

                var path = context.HttpContext.Request.Path.Value ?? string.Empty;
                var message = ResolveRejectedMessage(path);

                var response = new ApiErrorResponse(
                    new ApiErrorDetail("TOO_MANY_REQUESTS", message, Array.Empty<ApiValidationErrorItem>()),
                    correlationId);

                await context.HttpContext.Response.WriteAsJsonAsync(response, cancellationToken);
            };

            options.AddPolicy(LoginPolicy, httpContext =>
                FixedWindowPartition(GetClientIp(httpContext), permitLimit: 5, TimeSpan.FromMinutes(1)));

            options.AddPolicy(RegisterPolicy, httpContext =>
                FixedWindowPartition($"reg_{GetClientIp(httpContext)}", permitLimit: 5, TimeSpan.FromMinutes(10)));

            options.AddPolicy(MediaUploadPolicy, httpContext =>
                FixedWindowPartition(GetUserOrIpPartitionKey(httpContext, "media"), permitLimit: 20, TimeSpan.FromMinutes(1)));

            options.AddPolicy(ArticleWritePolicy, httpContext =>
                FixedWindowPartition(GetUserOrIpPartitionKey(httpContext, "article"), permitLimit: 15, TimeSpan.FromMinutes(1)));

            options.AddPolicy(PublicSearchPolicy, httpContext =>
                FixedWindowPartition($"pub_search_{GetClientIp(httpContext)}", permitLimit: 60, TimeSpan.FromMinutes(1)));

            options.AddPolicy(AiCategorizePolicy, httpContext =>
                FixedWindowPartition(GetUserOrIpPartitionKey(httpContext, "user"), permitLimit: 10, TimeSpan.FromMinutes(1)));

            options.AddPolicy(AiSearchPolicy, httpContext =>
                FixedWindowPartition(GetClientIp(httpContext), permitLimit: 30, TimeSpan.FromMinutes(1)));

            options.AddPolicy(AiRegenerateSummaryPolicy, httpContext =>
                FixedWindowPartition(GetUserOrIpPartitionKey(httpContext, "user"), permitLimit: 5, TimeSpan.FromMinutes(1)));

            options.AddPolicy(CommentCreatePolicy, httpContext =>
                FixedWindowPartition(GetUserOrIpPartitionKey(httpContext, "comment_user"), permitLimit: 5, TimeSpan.FromMinutes(1)));
        });

        return services;
    }

    private static string ResolveRejectedMessage(string path)
    {
        if (path.Contains("/auth/register", StringComparison.OrdinalIgnoreCase))
            return "Bạn đang gửi quá nhiều yêu cầu đăng ký tài khoản. Vui lòng thử lại sau 10 phút.";
        if (path.Contains("/media/upload", StringComparison.OrdinalIgnoreCase))
            return "Bạn đang tải ảnh lên quá nhanh. Vui lòng thử lại sau 1 phút.";
        if (path.Contains("/comments", StringComparison.OrdinalIgnoreCase))
            return "Bạn đang bình luận quá nhanh (tối đa 5 bình luận/phút). Vui lòng thử lại sau ít phút.";
        if (path.Contains("/ai/categorize", StringComparison.OrdinalIgnoreCase))
            return "Quá nhiều yêu cầu phân loại AI. Vui lòng thử lại sau 1 phút.";
        if (path.Contains("/ai/search", StringComparison.OrdinalIgnoreCase))
            return "Quá nhiều yêu cầu tìm kiếm AI. Vui lòng thử lại sau 1 phút.";
        if (path.Contains("/search/discover", StringComparison.OrdinalIgnoreCase) ||
            path.Contains("/authors", StringComparison.OrdinalIgnoreCase))
            return "Bạn đang tìm kiếm quá nhanh. Vui lòng thử lại sau ít phút.";
        if (path.Contains("/ai-summary/regenerate", StringComparison.OrdinalIgnoreCase))
            return "Quá nhiều yêu cầu tạo lại tóm tắt AI. Vui lòng thử lại sau 1 phút.";
        if (path.Contains("/articles/preview/shorten", StringComparison.OrdinalIgnoreCase))
            return "Quá nhiều yêu cầu rút gọn liên kết xem trước. Vui lòng thử lại sau 1 phút.";
        if (path.Contains("/articles", StringComparison.OrdinalIgnoreCase) && !path.Contains("/ai-summary", StringComparison.OrdinalIgnoreCase))
            return "Bạn đang lưu hoặc cập nhật bài viết quá nhanh. Vui lòng thử lại sau ít phút.";

        return "Quá nhiều yêu cầu. Vui lòng thử lại sau 1 phút.";
    }

    private static string GetClientIp(HttpContext httpContext) =>
        httpContext.Connection.RemoteIpAddress?.ToString()
        ?? httpContext.Request.Headers["X-Forwarded-For"].FirstOrDefault()
        ?? "unknown";

    private static string GetUserOrIpPartitionKey(HttpContext httpContext, string prefix)
    {
        var userId = httpContext.User.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? httpContext.User.FindFirst("sub")?.Value;
        return !string.IsNullOrWhiteSpace(userId)
            ? $"{prefix}_{userId}"
            : GetClientIp(httpContext);
    }

    private static RateLimitPartition<string> FixedWindowPartition(string partitionKey, int permitLimit, TimeSpan window) =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: partitionKey,
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = permitLimit,
                Window = window,
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                QueueLimit = 0
            });
}
