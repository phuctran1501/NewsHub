namespace NewsHub.Application.Tests.Features.Seo;

using System.Globalization;
using System.Xml.Linq;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using MockQueryable.Moq;
using Moq;
using NewsHub.API.Controllers;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Application.Features.Seo.DTOs;
using NewsHub.Application.Features.Seo.Options;
using NewsHub.Application.Features.Seo.Queries.GetArticleOpenGraph;
using NewsHub.Application.Features.Seo.Queries.GetGoogleNewsSitemap;
using NewsHub.Application.Features.Seo.Queries.GetRssFeed;
using NewsHub.Domain.Constants;
using NewsHub.Domain.Entities;
using NewsHub.Domain.Enums;
using NewsHub.Domain.Exceptions;
using Xunit;

public class SeoQueriesAndControllerTests
{
    private readonly Mock<IApplicationDbContext> _dbContextMock = new();
    private readonly Mock<ICacheService> _cacheMock = new();
    private readonly IOptions<SeoOptions> _seoOptions = Options.Create(new SeoOptions
    {
        SiteBaseUrl = "https://newshub.vn",
        SiteName = "NewsHub",
        SiteDescription = "Nền tảng báo điện tử tích hợp AI.",
        DefaultOgImageUrl = "https://res.cloudinary.com/demo/default-og.webp",
        Language = "vi"
    });

    private static Article BuildArticle(
        string title,
        string slug,
        ArticleStatus status,
        DateTimeOffset? publishedAt,
        Category? category = null,
        List<string>? aiBullets = null,
        string? coverUrl = "https://res.cloudinary.com/demo/cover.webp",
        string? tagName = "AI 2026")
    {
        var article = new Article
        {
            Id = Guid.NewGuid(),
            AuthorId = Guid.NewGuid(),
            Author = new User
            {
                Id = Guid.NewGuid(),
                Email = "journalist@newshub.vn",
                PasswordHash = "hash",
                FullName = "Nguyễn Minh Quân"
            },
            Title = title,
            Slug = slug,
            ContentHtml = "<p>Đây là nội dung bài viết <strong>chi tiết</strong> &amp; chuyên sâu về công nghệ.</p>",
            Status = status,
            PublishedAt = publishedAt,
            CreatedAt = publishedAt ?? DateTimeOffset.UtcNow,
            CoverImage = coverUrl is not null
                ? new MediaFile
                {
                    Id = Guid.NewGuid(),
                    PublicId = "covers/test",
                    Url = coverUrl,
                    OriginalFileName = "cover.webp",
                    Format = "webp",
                    Bytes = 120_000,
                    Width = 1200,
                    Height = 630,
                    Folder = MediaFolder.ArticleCover,
                    UploadedByUserId = Guid.NewGuid()
                }
                : null
        };

        if (category is not null)
        {
            article.ArticleCategories.Add(new ArticleCategory
            {
                ArticleId = article.Id,
                CategoryId = category.Id,
                Category = category
            });
        }

        if (aiBullets is not null)
        {
            article.AiSummary = new AiSummary
            {
                ArticleId = article.Id,
                BulletPoints = aiBullets
            };
        }

        if (!string.IsNullOrWhiteSpace(tagName))
        {
            var tag = new Tag { Id = Guid.NewGuid(), Name = tagName, Slug = "ai-2026" };
            article.ArticleTags.Add(new ArticleTag
            {
                ArticleId = article.Id,
                TagId = tag.Id,
                Tag = tag
            });
        }

        return article;
    }

    [Fact]
    public async Task GetRssFeed_ShouldReturnLatest20PublishedArticles_PreferringAiSummary_AndProduceValidRfc822Xml()
    {
        // Arrange
        var techCategory = new Category { Id = Guid.NewGuid(), Name = "Công nghệ", Slug = "cong-nghe" };
        var articles = new List<Article>();
        var now = DateTimeOffset.UtcNow;

        for (var i = 1; i <= 25; i++)
        {
            articles.Add(BuildArticle(
                i == 1 ? $"Bài viết công nghệ\x0B số {i}" : $"Bài viết công nghệ số {i}",
                $"bai-viet-cong-nghe-{i}",
                ArticleStatus.Published,
                now.AddMinutes(-i),
                techCategory,
                aiBullets: i == 1 ? ["Tóm tắt AI ý 1.", "Tóm tắt AI ý 2."] : null));
        }

        articles.Add(BuildArticle("Bài nháp", "bai-nhap", ArticleStatus.Draft, null, techCategory));

        _dbContextMock.Setup(db => db.Articles).Returns(articles.BuildMockDbSet().Object);
        _dbContextMock.Setup(db => db.Categories).Returns(new List<Category> { techCategory }.BuildMockDbSet().Object);

        var handler = new GetRssFeedQueryHandler(_dbContextMock.Object, _cacheMock.Object, _seoOptions);

        // Act
        var feed = await handler.Handle(new GetRssFeedQuery(), CancellationToken.None);
        var xml = SeoController.BuildRssXml(feed, "https://api.newshub.vn/api/v1/rss");

        // Assert
        Assert.Equal(20, feed.Items.Count);
        Assert.Equal("bai-viet-cong-nghe-1", feed.Items[0].Slug);
        Assert.Contains("Tóm tắt AI ý 1.", feed.Items[0].Description);
        Assert.DoesNotContain("<p>", feed.Items[1].Description);

        var doc = XDocument.Parse(xml);
        Assert.Equal("utf-8", doc.Declaration?.Encoding);
        var rss = doc.Root!;
        Assert.Equal("rss", rss.Name.LocalName);
        Assert.Equal("2.0", rss.Attribute("version")?.Value);

        var items = rss.Element("channel")!.Elements("item").ToList();
        Assert.Equal(20, items.Count);

        var pubDateText = items[0].Element("pubDate")!.Value;
        Assert.True(DateTimeOffset.TryParseExact(pubDateText, "r", CultureInfo.InvariantCulture, DateTimeStyles.None, out _));
        Assert.NotNull(items[0].Element("enclosure"));
        XNamespace dcNs = "http://purl.org/dc/elements/1.1/";
        Assert.Equal("Nguyễn Minh Quân", items[0].Element(dcNs + "creator")?.Value);
        Assert.DoesNotContain("\x0B", items[0].Element("title")!.Value);
    }

    [Fact]
    public async Task GetRssFeed_WhenCategoryNotFound_ShouldThrowNotFoundException()
    {
        // Arrange
        _dbContextMock.Setup(db => db.Categories).Returns(new List<Category>().BuildMockDbSet().Object);
        _dbContextMock.Setup(db => db.Articles).Returns(new List<Article>().BuildMockDbSet().Object);

        var handler = new GetRssFeedQueryHandler(_dbContextMock.Object, _cacheMock.Object, _seoOptions);

        // Act & Assert
        var ex = await Assert.ThrowsAsync<NotFoundException>(
            () => handler.Handle(new GetRssFeedQuery("khong-ton-tai"), CancellationToken.None));
        Assert.Equal(ErrorCodes.CategoryNotFound, ex.ErrorCode);
    }

    [Fact]
    public async Task GetGoogleNewsSitemap_ShouldIncludeOnlyPublishedArticlesWithin48Hours_AndProduceValidNewsXml()
    {
        // Arrange
        var now = DateTimeOffset.UtcNow;
        var recentPublished = BuildArticle("Tin nóng 2 giờ trước", "tin-nong-2h", ArticleStatus.Published, now.AddHours(-2));
        var oldPublished = BuildArticle("Tin cũ 72 giờ trước", "tin-cu-72h", ArticleStatus.Published, now.AddHours(-72));
        var recentDraft = BuildArticle("Bản nháp mới", "ban-nhap-moi", ArticleStatus.Draft, now.AddHours(-1));

        _dbContextMock.Setup(db => db.Articles)
            .Returns(new List<Article> { recentPublished, oldPublished, recentDraft }.BuildMockDbSet().Object);

        var handler = new GetGoogleNewsSitemapQueryHandler(_dbContextMock.Object, _cacheMock.Object, _seoOptions);

        // Act
        var data = await handler.Handle(new GetGoogleNewsSitemapQuery(), CancellationToken.None);
        var xml = SeoController.BuildGoogleNewsSitemapXml(data);

        // Assert
        Assert.Single(data.Items);
        Assert.Equal("tin-nong-2h", data.Items[0].Slug);

        var doc = XDocument.Parse(xml);
        XNamespace smNs = "http://www.sitemaps.org/schemas/sitemap/0.9";
        XNamespace newsNs = "http://www.google.com/schemas/sitemap-news/0.9";

        var urls = doc.Root!.Elements(smNs + "url").ToList();
        Assert.Single(urls);
        Assert.Equal("https://newshub.vn/articles/tin-nong-2h", urls[0].Element(smNs + "loc")?.Value);
        Assert.Equal("NewsHub", urls[0].Element(newsNs + "news")?.Element(newsNs + "publication")?.Element(newsNs + "name")?.Value);
        Assert.Equal("AI 2026", urls[0].Element(newsNs + "news")?.Element(newsNs + "keywords")?.Value);
    }

    [Fact]
    public async Task GetArticleOpenGraph_ShouldReturnEncodedMetaTags_WithoutRedirectForCrawlers_AndWithRedirectForBrowsers()
    {
        // Arrange
        var article = BuildArticle(
            "Kinh tế \"Xanh\" & Chuyển đổi <Số>",
            "kinh-te-xanh",
            ArticleStatus.Published,
            DateTimeOffset.UtcNow.AddHours(-3),
            aiBullets: ["Tăng trưởng bền vững & giảm phát thải."]);

        _dbContextMock.Setup(db => db.Articles).Returns(new List<Article> { article }.BuildMockDbSet().Object);

        var handler = new GetArticleOpenGraphQueryHandler(_dbContextMock.Object, _cacheMock.Object, _seoOptions);
        var meta = await handler.Handle(new GetArticleOpenGraphQuery("kinh-te-xanh"), CancellationToken.None);

        var mediatorMock = new Mock<ISender>();
        mediatorMock
            .Setup(m => m.Send(It.IsAny<GetArticleOpenGraphQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(meta);

        // Act — Facebook Crawler
        var crawlerController = new SeoController(mediatorMock.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            }
        };
        crawlerController.HttpContext.Request.Headers.UserAgent = "facebookexternalhit/1.1 (+http://www.facebook.com/externalhit_uatext.php)";
        var crawlerResult = Assert.IsType<ContentResult>(await crawlerController.GetArticleOpenGraph("kinh-te-xanh"));

        // Act — Normal Browser
        var browserController = new SeoController(mediatorMock.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            }
        };
        browserController.HttpContext.Request.Headers.UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) Chrome/131.0.0.0";
        var browserResult = Assert.IsType<ContentResult>(await browserController.GetArticleOpenGraph("kinh-te-xanh"));

        // Assert
        Assert.Equal("User-Agent", crawlerController.HttpContext.Response.Headers["Vary"].ToString());
        Assert.Equal("public, max-age=900", crawlerController.HttpContext.Response.Headers["Cache-Control"].ToString());
        Assert.Equal("User-Agent", browserController.HttpContext.Response.Headers["Vary"].ToString());
        Assert.Equal("private, no-store", browserController.HttpContext.Response.Headers["Cache-Control"].ToString());

        Assert.Contains("property=\"og:title\" content=\"Kinh tế &quot;Xanh&quot; &amp; Chuyển đổi &lt;Số&gt;\"", crawlerResult.Content);
        Assert.Contains("property=\"og:image\" content=\"https://res.cloudinary.com/demo/cover.webp\"", crawlerResult.Content);
        Assert.Contains("property=\"og:url\" content=\"https://newshub.vn/articles/kinh-te-xanh\"", crawlerResult.Content);
        Assert.DoesNotContain("http-equiv=\"refresh\"", crawlerResult.Content);

        Assert.Contains("http-equiv=\"refresh\"", browserResult.Content);
        Assert.Contains("window.location.replace(\"https://newshub.vn/articles/kinh-te-xanh\")", browserResult.Content);
    }

    [Fact]
    public async Task GetArticleOpenGraph_WhenArticleIsDraftOrMissing_ShouldThrowNotFoundException()
    {
        // Arrange
        var draft = BuildArticle("Draft", "draft-slug", ArticleStatus.Draft, null);
        _dbContextMock.Setup(db => db.Articles).Returns(new List<Article> { draft }.BuildMockDbSet().Object);

        var handler = new GetArticleOpenGraphQueryHandler(_dbContextMock.Object, _cacheMock.Object, _seoOptions);

        // Act & Assert
        var ex = await Assert.ThrowsAsync<NotFoundException>(
            () => handler.Handle(new GetArticleOpenGraphQuery("draft-slug"), CancellationToken.None));
        Assert.Equal(ErrorCodes.ArticleNotFound, ex.ErrorCode);
    }
}
