namespace NewsHub.Application.Features.Articles.Constants;

public static class ArticleCacheKeys
{
    public static string ArticleSlug(string slug) => $"articles:slug:{slug.ToLowerInvariant()}";
    public static string ArticleDetail(Guid id) => $"articles:detail:{id}";
    public static string ArticleRelated(Guid id) => $"articles:related:{id}";

    // Debounced View Counter & Anti-Abuse
    public static string ViewsBuffer(Guid id) => $"article:{id}:views_buffer";
    public static string ViewDebounce(Guid id, string fingerprint) => $"article:{id}:viewed:{fingerprint}";
    public const string DirtyViewsSet = "articles:dirty_views";

    // Rate Limiting
    public static string ReportRateLimit(Guid userId) => $"ratelimit:report:{userId}:{DateTime.UtcNow:yyyyMMddHH}";

    // Draft Preview Short Links (TTL 2h)
    public static string DraftPreviewShort(string code) => $"articles:preview:short:{code}";
}
