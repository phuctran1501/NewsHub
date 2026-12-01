namespace NewsHub.Application.Features.Seo.Options;

/// <summary>
/// Cấu hình SEO & Social Graph cho RSS Feed, Google News Sitemap và OpenGraph Prerender.
/// </summary>
public sealed class SeoOptions
{
    public const string SectionName = "Seo";

    public string SiteBaseUrl { get; set; } = "https://newshub.vn";
    public string SiteName { get; set; } = "NewsHub";
    public string SiteDescription { get; set; } = "NewsHub — Nền tảng báo điện tử và hệ điều hành tòa soạn số đa đơn vị tích hợp trí tuệ nhân tạo.";
    public string? DefaultOgImageUrl { get; set; }
    public string Language { get; set; } = "vi";

    public string GetNormalizedBaseUrl()
    {
        var raw = string.IsNullOrWhiteSpace(SiteBaseUrl) ? "https://newshub.vn" : SiteBaseUrl.Trim();
        return raw.TrimEnd('/');
    }
}
