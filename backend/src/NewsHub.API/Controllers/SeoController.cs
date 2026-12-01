namespace NewsHub.API.Controllers;

using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Xml;
using System.Xml.Linq;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NewsHub.Application.Features.Seo.DTOs;
using NewsHub.Application.Features.Seo.Helpers;
using NewsHub.Application.Features.Seo.Queries.GetArticleOpenGraph;
using NewsHub.Application.Features.Seo.Queries.GetGoogleNewsSitemap;
using NewsHub.Application.Features.Seo.Queries.GetRssFeed;

/// <summary>
/// Các endpoint chuẩn hóa SEO & Social Graph: RSS 2.0, Google News Sitemap và Dynamic OpenGraph Prerender.
/// </summary>
[ApiController]
[AllowAnonymous]
public sealed class SeoController(ISender mediator) : ControllerBase
{
    private static readonly XNamespace AtomNs = "http://www.w3.org/2005/Atom";
    private static readonly XNamespace DcNs = "http://purl.org/dc/elements/1.1/";
    private static readonly XNamespace MediaNs = "http://search.yahoo.com/mrss/";
    private static readonly XNamespace SitemapNs = "http://www.sitemaps.org/schemas/sitemap/0.9";
    private static readonly XNamespace NewsNs = "http://www.google.com/schemas/sitemap-news/0.9";
    private static readonly XNamespace ImageNs = "http://www.google.com/schemas/sitemap-image/1.0";

    private static readonly string[] SocialCrawlerTokens =
    [
        "facebookexternalhit",
        "facebot",
        "zalo",
        "twitterbot",
        "linkedinbot",
        "telegrambot",
        "discordbot",
        "slackbot",
        "whatsapp",
        "googlebot",
        "bingbot",
        "pinterest",
        "skypeuripreview"
    ];

    /// <summary>
    /// RSS 2.0 Feed tổng hợp 20 bài viết mới nhất đã xuất bản.
    /// </summary>
    [HttpGet("/api/v1/rss")]
    [Produces("application/rss+xml")]
    public async Task<IActionResult> GetRssFeed(CancellationToken cancellationToken = default)
    {
        var data = await mediator.Send(new GetRssFeedQuery(), cancellationToken);
        var selfUrl = BuildCurrentRequestUrl("/api/v1/rss", data.ChannelLink);
        var xml = BuildRssXml(data, selfUrl);

        SetCacheControl("public, max-age=300");
        return Content(xml, "application/rss+xml; charset=utf-8", Encoding.UTF8);
    }

    /// <summary>
    /// RSS 2.0 Feed theo chuyên mục (20 bài viết mới nhất thuộc chuyên mục).
    /// </summary>
    [HttpGet("/api/v1/rss/{categorySlug}")]
    [Produces("application/rss+xml")]
    public async Task<IActionResult> GetCategoryRssFeed(
        [FromRoute] string categorySlug,
        CancellationToken cancellationToken = default)
    {
        var data = await mediator.Send(new GetRssFeedQuery(categorySlug), cancellationToken);
        var selfUrl = BuildCurrentRequestUrl($"/api/v1/rss/{Uri.EscapeDataString(categorySlug)}", data.ChannelLink);
        var xml = BuildRssXml(data, selfUrl);

        SetCacheControl("public, max-age=300");
        return Content(xml, "application/rss+xml; charset=utf-8", Encoding.UTF8);
    }

    /// <summary>
    /// Google News Sitemap XML liệt kê các bài viết xuất bản trong vòng 48 giờ gần nhất.
    /// </summary>
    [HttpGet("/sitemap-news.xml")]
    [HttpGet("/api/v1/seo/sitemap-news.xml")]
    [Produces("application/xml")]
    public async Task<IActionResult> GetGoogleNewsSitemap(CancellationToken cancellationToken = default)
    {
        var data = await mediator.Send(new GetGoogleNewsSitemapQuery(), cancellationToken);
        var xml = BuildGoogleNewsSitemapXml(data);

        SetCacheControl("public, max-age=300");
        return Content(xml, "application/xml; charset=utf-8", Encoding.UTF8);
    }

    /// <summary>
    /// Dynamic OpenGraph / Social Graph Prerender Endpoint cho crawler Facebook, Zalo, X, Telegram...
    /// Crawler nhận HTML tĩnh giàu thẻ meta OG; trình duyệt người dùng thật tự chuyển hướng sang SPA.
    /// </summary>
    [HttpGet("/share/articles/{slug}")]
    [HttpGet("/api/v1/seo/og/articles/{slug}")]
    [Produces("text/html")]
    public async Task<IActionResult> GetArticleOpenGraph(
        [FromRoute] string slug,
        CancellationToken cancellationToken = default)
    {
        var metadata = await mediator.Send(new GetArticleOpenGraphQuery(slug), cancellationToken);
        var userAgent = Request?.Headers.UserAgent.ToString();
        var isCrawler = IsSocialOrSearchCrawler(userAgent);
        var html = BuildOpenGraphHtml(metadata, includeBrowserRedirect: !isCrawler);

        if (Response is not null)
        {
            Response.Headers["Vary"] = "User-Agent";
        }
        SetCacheControl(isCrawler ? "public, max-age=900" : "private, no-store");
        return Content(html, "text/html; charset=utf-8", Encoding.UTF8);
    }

    public static bool IsSocialOrSearchCrawler(string? userAgent)
    {
        if (string.IsNullOrWhiteSpace(userAgent))
        {
            return false;
        }

        foreach (var token in SocialCrawlerTokens)
        {
            if (userAgent.Contains(token, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    public static string BuildRssXml(RssFeedDataDto feed, string selfFeedUrl)
    {
        var baseUrl = ExtractOrigin(feed.ChannelLink);

        var channel = new XElement("channel",
            new XElement("title", SeoTextHelper.SanitizeXmlText(feed.ChannelTitle)),
            new XElement("link", feed.ChannelLink),
            new XElement("description", SeoTextHelper.SanitizeXmlText(feed.ChannelDescription)),
            new XElement("language", SeoTextHelper.SanitizeXmlText(feed.Language)),
            new XElement("lastBuildDate", FormatRfc822(feed.LastBuildDate)),
            new XElement(AtomNs + "link",
                new XAttribute("href", selfFeedUrl),
                new XAttribute("rel", "self"),
                new XAttribute("type", "application/rss+xml")));

        foreach (var item in feed.Items)
        {
            var articleUrl = $"{baseUrl}/articles/{Uri.EscapeDataString(item.Slug)}";
            var itemElement = new XElement("item",
                new XElement("title", SeoTextHelper.SanitizeXmlText(item.Title)),
                new XElement("link", articleUrl),
                new XElement("guid", new XAttribute("isPermaLink", "true"), articleUrl),
                new XElement("pubDate", FormatRfc822(item.PublishedAt)),
                new XElement("description", SeoTextHelper.SanitizeXmlText(item.Description)));

            if (!string.IsNullOrWhiteSpace(item.AuthorName))
            {
                itemElement.Add(new XElement(DcNs + "creator", SeoTextHelper.SanitizeXmlText(item.AuthorName)));
            }

            if (!string.IsNullOrWhiteSpace(item.PrimaryCategoryName))
            {
                itemElement.Add(new XElement("category", SeoTextHelper.SanitizeXmlText(item.PrimaryCategoryName)));
            }

            if (IsAbsoluteHttpUrl(item.CoverImageUrl))
            {
                var mimeType = SeoTextHelper.GetImageMimeType(item.CoverImageFormat);
                var length = Math.Max(0L, item.CoverImageBytes);

                itemElement.Add(new XElement("enclosure",
                    new XAttribute("url", item.CoverImageUrl!),
                    new XAttribute("length", length.ToString(CultureInfo.InvariantCulture)),
                    new XAttribute("type", mimeType)));

                itemElement.Add(new XElement(MediaNs + "content",
                    new XAttribute("url", item.CoverImageUrl!),
                    new XAttribute("medium", "image"),
                    new XAttribute("type", mimeType)));
            }

            channel.Add(itemElement);
        }

        var doc = new XDocument(
            new XDeclaration("1.0", "utf-8", null),
            new XElement("rss",
                new XAttribute("version", "2.0"),
                new XAttribute(XNamespace.Xmlns + "atom", AtomNs),
                new XAttribute(XNamespace.Xmlns + "dc", DcNs),
                new XAttribute(XNamespace.Xmlns + "media", MediaNs),
                channel));

        return SerializeXml(doc);
    }

    public static string BuildGoogleNewsSitemapXml(GoogleNewsSitemapDataDto sitemap)
    {
        var baseUrl = sitemap.SiteBaseUrl.TrimEnd('/');
        var urlset = new XElement(SitemapNs + "urlset",
            new XAttribute(XNamespace.Xmlns + "news", NewsNs),
            new XAttribute(XNamespace.Xmlns + "image", ImageNs));

        foreach (var item in sitemap.Items)
        {
            var articleUrl = $"{baseUrl}/articles/{Uri.EscapeDataString(item.Slug)}";
            var cleanTitle = SeoTextHelper.SanitizeXmlText(item.Title);
            var newsElement = new XElement(NewsNs + "news",
                new XElement(NewsNs + "publication",
                    new XElement(NewsNs + "name", SeoTextHelper.SanitizeXmlText(sitemap.SiteName)),
                    new XElement(NewsNs + "language", SeoTextHelper.SanitizeXmlText(sitemap.Language))),
                new XElement(NewsNs + "publication_date",
                    item.PublishedAt.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture)),
                new XElement(NewsNs + "title", cleanTitle));

            if (item.Tags.Count > 0)
            {
                var cleanKeywords = string.Join(", ", item.Tags.Select(SeoTextHelper.SanitizeXmlText).Where(t => !string.IsNullOrWhiteSpace(t)));
                if (!string.IsNullOrWhiteSpace(cleanKeywords))
                {
                    newsElement.Add(new XElement(NewsNs + "keywords", cleanKeywords));
                }
            }

            var urlElement = new XElement(SitemapNs + "url",
                new XElement(SitemapNs + "loc", articleUrl),
                newsElement);

            if (IsAbsoluteHttpUrl(item.CoverImageUrl))
            {
                urlElement.Add(new XElement(ImageNs + "image",
                    new XElement(ImageNs + "loc", item.CoverImageUrl!),
                    new XElement(ImageNs + "title", cleanTitle)));
            }

            urlset.Add(urlElement);
        }

        var doc = new XDocument(
            new XDeclaration("1.0", "utf-8", null),
            urlset);

        return SerializeXml(doc);
    }

    public static string BuildOpenGraphHtml(OpenGraphMetadataDto meta, bool includeBrowserRedirect)
    {
        var safeCanonical = IsAbsoluteHttpUrl(meta.CanonicalUrl) ? meta.CanonicalUrl : "https://newshub.vn";
        var encodedTitle = WebUtility.HtmlEncode(meta.Title);
        var encodedSiteName = WebUtility.HtmlEncode(meta.SiteName);
        var encodedDescription = WebUtility.HtmlEncode(meta.Description);
        var encodedCanonical = WebUtility.HtmlEncode(safeCanonical);
        var encodedAuthor = WebUtility.HtmlEncode(meta.AuthorName);
        var publishedIso = meta.PublishedAt.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);

        var sb = new StringBuilder(1024);
        sb.AppendLine("<!doctype html>");
        sb.AppendLine("<html lang=\"vi\">");
        sb.AppendLine("<head>");
        sb.AppendLine("  <meta charset=\"utf-8\" />");
        sb.AppendLine($"  <title>{encodedTitle} | {encodedSiteName}</title>");
        sb.AppendLine($"  <meta name=\"description\" content=\"{encodedDescription}\" />");
        sb.AppendLine($"  <link rel=\"canonical\" href=\"{encodedCanonical}\" />");
        sb.AppendLine("  <meta property=\"og:type\" content=\"article\" />");
        sb.AppendLine("  <meta property=\"og:locale\" content=\"vi_VN\" />");
        sb.AppendLine($"  <meta property=\"og:site_name\" content=\"{encodedSiteName}\" />");
        sb.AppendLine($"  <meta property=\"og:title\" content=\"{encodedTitle}\" />");
        sb.AppendLine($"  <meta property=\"og:description\" content=\"{encodedDescription}\" />");
        sb.AppendLine($"  <meta property=\"og:url\" content=\"{encodedCanonical}\" />");

        if (IsAbsoluteHttpUrl(meta.ImageUrl))
        {
            var encodedImage = WebUtility.HtmlEncode(meta.ImageUrl);
            sb.AppendLine($"  <meta property=\"og:image\" content=\"{encodedImage}\" />");
            sb.AppendLine($"  <meta property=\"og:image:alt\" content=\"{encodedTitle}\" />");
            sb.AppendLine("  <meta name=\"twitter:card\" content=\"summary_large_image\" />");
            sb.AppendLine($"  <meta name=\"twitter:image\" content=\"{encodedImage}\" />");
        }
        else
        {
            sb.AppendLine("  <meta name=\"twitter:card\" content=\"summary\" />");
        }

        sb.AppendLine($"  <meta name=\"twitter:title\" content=\"{encodedTitle}\" />");
        sb.AppendLine($"  <meta name=\"twitter:description\" content=\"{encodedDescription}\" />");
        sb.AppendLine($"  <meta property=\"article:published_time\" content=\"{publishedIso}\" />");
        sb.AppendLine($"  <meta property=\"article:author\" content=\"{encodedAuthor}\" />");

        if (meta.UpdatedAt.HasValue)
        {
            var modifiedIso = meta.UpdatedAt.Value.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);
            sb.AppendLine($"  <meta property=\"article:modified_time\" content=\"{modifiedIso}\" />");
        }

        if (!string.IsNullOrWhiteSpace(meta.CategoryName))
        {
            sb.AppendLine($"  <meta property=\"article:section\" content=\"{WebUtility.HtmlEncode(meta.CategoryName)}\" />");
        }

        foreach (var tag in meta.Tags)
        {
            if (!string.IsNullOrWhiteSpace(tag))
            {
                sb.AppendLine($"  <meta property=\"article:tag\" content=\"{WebUtility.HtmlEncode(tag)}\" />");
            }
        }

        if (includeBrowserRedirect)
        {
            sb.AppendLine($"  <meta http-equiv=\"refresh\" content=\"0;url={encodedCanonical}\" />");
            var jsUrlLiteral = JsonSerializer.Serialize(safeCanonical);
            sb.AppendLine($"  <script>window.location.replace({jsUrlLiteral});</script>");
        }

        sb.AppendLine("</head>");
        sb.AppendLine("<body>");
        sb.AppendLine($"  <h1>{encodedTitle}</h1>");
        sb.AppendLine($"  <p>{encodedDescription}</p>");
        sb.AppendLine($"  <p><a href=\"{encodedCanonical}\">Đọc bài viết đầy đủ trên {encodedSiteName}</a></p>");
        sb.AppendLine("</body>");
        sb.AppendLine("</html>");

        return sb.ToString();
    }

    private void SetCacheControl(string value)
    {
        if (Response is not null)
        {
            Response.Headers["Cache-Control"] = value;
        }
    }

    private string BuildCurrentRequestUrl(string fallbackPath, string fallbackChannelLink)
    {
        if (Request is not null && Request.Host.HasValue)
        {
            var scheme = string.IsNullOrWhiteSpace(Request.Scheme) ? "https" : Request.Scheme;
            return $"{scheme}://{Request.Host}{Request.PathBase}{Request.Path}";
        }

        return $"{ExtractOrigin(fallbackChannelLink)}{fallbackPath}";
    }

    private static string ExtractOrigin(string url)
    {
        if (Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            return uri.IsDefaultPort
                ? $"{uri.Scheme}://{uri.Host}"
                : $"{uri.Scheme}://{uri.Host}:{uri.Port}";
        }

        return "https://newshub.vn";
    }

    private static bool IsAbsoluteHttpUrl(string? url)
    {
        return !string.IsNullOrWhiteSpace(url)
               && Uri.TryCreate(url, UriKind.Absolute, out var uri)
               && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
    }

    private static string FormatRfc822(DateTimeOffset dateTimeOffset)
    {
        return dateTimeOffset.ToUniversalTime().ToString("r", CultureInfo.InvariantCulture);
    }

    private static string SerializeXml(XDocument doc)
    {
        var settings = new XmlWriterSettings
        {
            Encoding = Encoding.UTF8,
            Indent = true,
            OmitXmlDeclaration = false
        };

        using var stringWriter = new Utf8StringWriter();
        using (var xmlWriter = XmlWriter.Create(stringWriter, settings))
        {
            doc.Save(xmlWriter);
        }

        return stringWriter.ToString();
    }

    private sealed class Utf8StringWriter : StringWriter
    {
        public override Encoding Encoding => Encoding.UTF8;
    }
}
