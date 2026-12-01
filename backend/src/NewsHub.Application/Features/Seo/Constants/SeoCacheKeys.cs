namespace NewsHub.Application.Features.Seo.Constants;

public static class SeoCacheKeys
{
    public const string RssAll = "seo:rss:all";
    public static string RssByCategory(string categorySlug) => $"seo:rss:cat:{categorySlug.Trim().ToLowerInvariant()}";
    public const string GoogleNewsSitemap = "seo:sitemap:news";
    public static string ArticleOpenGraph(string slug) => $"seo:og:article:{slug.Trim().ToLowerInvariant()}";
}
