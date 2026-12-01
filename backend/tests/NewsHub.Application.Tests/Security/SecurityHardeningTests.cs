namespace NewsHub.Application.Tests.Security;

using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using NewsHub.API.Controllers;
using NewsHub.Infrastructure.Services;
using Xunit;

/// <summary>
/// Kiểm định bảo mật tự động: Chống Stored XSS trong Rich-Text HTML và Kiểm tra cấu hình RBAC trên Controllers.
/// </summary>
public class SecurityHardeningTests
{
    private readonly HtmlSanitizerService _sanitizer = new();

    [Theory]
    [InlineData("<script>alert('xss')</script><p>An toàn</p>")]
    [InlineData("<img src=\"x\" onerror=\"alert(document.cookie)\" />")]
    [InlineData("<a href=\"javascript:alert(1)\">Click</a>")]
    [InlineData("<svg onload=\"alert(1)\"></svg>")]
    [InlineData("<iframe src=\"https://evil.example/phish\"></iframe>")]
    [InlineData("<a href=\"data:text/html,<script>alert(1)</script>\">DataLink</a>")]
    public void HtmlSanitizer_WhenGivenMaliciousXssPayload_ShouldStripExecutableCode(string payload)
    {
        // Act
        var sanitized = _sanitizer.Sanitize(payload);

        // Assert
        Assert.DoesNotContain("<script", sanitized, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("onerror", sanitized, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("onload", sanitized, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("javascript:", sanitized, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("<iframe", sanitized, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("data:text/html", sanitized, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void HtmlSanitizer_WhenGivenValidEditorialRichText_ShouldPreserveSafeTagsAndAttributes()
    {
        // Arrange
        const string validHtml = """
            <h2>Tiêu đề phân tích</h2>
            <p>Nội dung báo chí chính thống.</p>
            <figure>
              <img src="https://res.cloudinary.com/demo/image/upload/sample.webp" alt="Ảnh minh họa" loading="lazy" />
              <figcaption>Nguồn: NewsHub</figcaption>
            </figure>
            """;

        // Act
        var sanitized = _sanitizer.Sanitize(validHtml);

        // Assert
        Assert.Contains("<h2>Tiêu đề phân tích</h2>", sanitized);
        Assert.Contains("<figure>", sanitized);
        Assert.Contains("<figcaption>Nguồn: NewsHub</figcaption>", sanitized);
        Assert.Contains("https://res.cloudinary.com/demo/image/upload/sample.webp", sanitized);
        Assert.Contains("alt=\"Ảnh minh họa\"", sanitized);
    }

    [Fact]
    public void HtmlSanitizer_WhenGivenTipTapTypographyStyles_ShouldPreserveColorFontSizeFontFamilyAndTextAlign()
    {
        // Arrange
        const string tipTapHtml = """
            <p style="text-align: center"><span style="color: #dc2626; font-size: 24px; font-family: Georgia, serif">Nội dung nổi bật</span></p>
            <ul data-list-style="dash"><li>Mục gạch ngang</li></ul>
            """;

        // Act
        var sanitized = _sanitizer.Sanitize(tipTapHtml);

        // Assert
        Assert.Contains("text-align", sanitized);
        Assert.Contains("color", sanitized);
        Assert.Contains("font-size", sanitized);
        Assert.Contains("font-family", sanitized);
        Assert.Contains("data-list-style=\"dash\"", sanitized);
    }

    [Fact]
    public void AdminController_ShouldEnforceAdminRoleAndHaveNoAllowAnonymousEndpoints()
    {
        var controllerType = typeof(AdminController);
        var authorizeAttr = controllerType.GetCustomAttribute<AuthorizeAttribute>();

        Assert.NotNull(authorizeAttr);
        Assert.Equal("Admin", authorizeAttr.Roles);

        var methods = controllerType.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
        Assert.All(methods, m => Assert.Null(m.GetCustomAttribute<AllowAnonymousAttribute>()));
    }

    [Theory]
    [InlineData(typeof(NotificationsController))]
    [InlineData(typeof(UserDashboardController))]
    [InlineData(typeof(AccountController))]
    public void ProtectedControllers_ShouldRequireAuthenticationAtControllerLevel(Type controllerType)
    {
        var authorizeAttr = controllerType.GetCustomAttribute<AuthorizeAttribute>();
        Assert.NotNull(authorizeAttr);

        var methods = controllerType.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
        Assert.All(methods, m => Assert.Null(m.GetCustomAttribute<AllowAnonymousAttribute>()));
    }
}
