namespace NewsHub.API.Extensions;

using System.Text.RegularExpressions;

/// <summary>
/// Quản lý cấu hình Cross-Origin Resource Sharing (CORS) cho ứng dụng.
/// </summary>
public static class CorsExtensions
{
    public const string FrontendCorsPolicy = "FrontendCorsPolicy";
    public const string DefaultVercelPreviewHostPattern = @"^newshub(?:-port)?(?:-[a-z0-9-]+-phuctran1501)?\.vercel\.app$";

    public static IServiceCollection AddCorsPolicy(
        this IServiceCollection services,
        IConfiguration configuration,
        bool isDevelopment = false)
    {
        var allowedOrigins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
            ?? ["http://localhost:5173", "https://localhost:5173"];

        var previewHostPattern = configuration["Cors:AllowedPreviewHostPattern"];
        if (string.IsNullOrWhiteSpace(previewHostPattern))
        {
            previewHostPattern = DefaultVercelPreviewHostPattern;
        }

        services.AddCors(options =>
        {
            options.AddPolicy(FrontendCorsPolicy, policy =>
            {
                policy.SetIsOriginAllowed(origin =>
                        IsOriginAllowed(origin, allowedOrigins, allowLocalhost: isDevelopment, previewHostPattern))
                      .AllowAnyHeader()
                      .AllowAnyMethod()
                      .AllowCredentials();
            });
        });

        return services;
    }

    /// <summary>
    /// Kiểm tra xem một origin có được phép truy cập theo chính sách CORS hay không.
    /// Chỉ cho phép các origin cấu hình tường minh, các preview deployment thuộc project NewsHub trên Vercel (HTTPS),
    /// và chỉ cho phép localhost/127.0.0.1 khi đang ở môi trường Development.
    /// </summary>
    public static bool IsOriginAllowed(
        string? origin,
        IEnumerable<string>? configuredOrigins = null,
        bool allowLocalhost = false,
        string? previewHostPattern = DefaultVercelPreviewHostPattern)
    {
        if (string.IsNullOrWhiteSpace(origin))
        {
            return false;
        }

        // 1. Chấp nhận các origin được cấu hình tường minh (appsettings.json / Render env vars)
        if (configuredOrigins != null && configuredOrigins.Contains(origin, StringComparer.OrdinalIgnoreCase))
        {
            return true;
        }

        if (Uri.TryCreate(origin, UriKind.Absolute, out var uri))
        {
            // 2. Chấp nhận Local Development chỉ khi bật allowLocalhost (Development)
            if (allowLocalhost &&
                (uri.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase) ||
                 uri.Host.Equals("127.0.0.1", StringComparison.OrdinalIgnoreCase)))
            {
                return true;
            }

            // 3. Chấp nhận Vercel Production & Dynamic PR Preview của đúng project NewsHub qua HTTPS
            if (uri.Scheme.Equals("https", StringComparison.OrdinalIgnoreCase) &&
                !string.IsNullOrWhiteSpace(previewHostPattern) &&
                Regex.IsMatch(
                    uri.Host,
                    previewHostPattern,
                    RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
                    TimeSpan.FromMilliseconds(100)))
            {
                return true;
            }
        }

        return false;
    }

    public static IApplicationBuilder UseCorsPolicy(this IApplicationBuilder app)
    {
        return app.UseCors(FrontendCorsPolicy);
    }
}
