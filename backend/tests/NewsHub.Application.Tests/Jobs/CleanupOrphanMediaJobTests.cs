namespace NewsHub.Application.Tests.Jobs;

using Microsoft.Extensions.Logging;
using MockQueryable.Moq;
using Moq;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Domain.Entities;
using NewsHub.Domain.Enums;
using NewsHub.Infrastructure.Jobs;
using Xunit;

public class CleanupOrphanMediaJobTests
{
    private readonly Mock<IApplicationDbContext> _dbContextMock = new();
    private readonly Mock<ICloudinaryService> _cloudinaryMock = new();
    private readonly Mock<ILogger<CleanupOrphanMediaJob>> _loggerMock = new();

    private CleanupOrphanMediaJob CreateJob(
        List<MediaFile> mediaFiles,
        List<Article>? articles = null,
        List<User>? users = null,
        List<Company>? companies = null)
    {
        var mediaSetMock = mediaFiles.BuildMockDbSet();
        mediaSetMock
            .Setup(s => s.Remove(It.IsAny<MediaFile>()))
            .Callback<MediaFile>(m => mediaFiles.Remove(m));

        _dbContextMock.Setup(db => db.MediaFiles).Returns(mediaSetMock.Object);
        _dbContextMock.Setup(db => db.Articles).Returns((articles ?? []).BuildMockDbSet().Object);
        _dbContextMock.Setup(db => db.Users).Returns((users ?? []).BuildMockDbSet().Object);
        _dbContextMock.Setup(db => db.Companies).Returns((companies ?? []).BuildMockDbSet().Object);
        _dbContextMock.Setup(db => db.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        return new CleanupOrphanMediaJob(_dbContextMock.Object, _cloudinaryMock.Object, _loggerMock.Object);
    }

    private static MediaFile CreateMedia(string publicId, string url, int daysOld, long bytes = 100_000, MediaFolder folder = MediaFolder.ArticleBody)
    {
        return new MediaFile
        {
            Id = Guid.NewGuid(),
            PublicId = publicId,
            Url = url,
            OriginalFileName = $"{publicId}.webp",
            Format = "webp",
            Bytes = bytes,
            Width = 1200,
            Height = 800,
            Folder = folder,
            UploadedByUserId = Guid.NewGuid(),
            CreatedAt = DateTimeOffset.UtcNow.AddDays(-daysOld)
        };
    }

    [Fact]
    public async Task ExecuteAsync_ShouldDeleteOnlyTrueOrphansOlderThan30Days_AndPreserveAllReferencedAssets()
    {
        // Arrange
        var orphan1 = CreateMedia("newshub/body/orphan_1", "https://res.cloudinary.com/demo/orphan_1.webp", daysOld: 45, bytes: 250_000);
        var orphan2 = CreateMedia("newshub/covers/orphan_2", "https://res.cloudinary.com/demo/orphan_2.webp", daysOld: 35, bytes: 350_000);
        var recentUnreferenced = CreateMedia("newshub/body/recent_1", "https://res.cloudinary.com/demo/recent_1.webp", daysOld: 10, bytes: 150_000);
        var draftCover = CreateMedia("newshub/covers/draft_cover", "https://res.cloudinary.com/demo/draft_cover.webp", daysOld: 60, bytes: 200_000, MediaFolder.ArticleCover);
        var bodyUrlMatch = CreateMedia("newshub/body/in_html_url", "https://res.cloudinary.com/demo/in_html_url.webp", daysOld: 50, bytes: 180_000);
        var bodyPublicIdMatch = CreateMedia("newshub/body/in_html_pubid", "https://res.cloudinary.com/demo/original_path.webp", daysOld: 50, bytes: 180_000);
        var userAvatar = CreateMedia("newshub/avatars/user_1", "https://res.cloudinary.com/demo/user_1.webp", daysOld: 90, bytes: 90_000, MediaFolder.Avatar);
        var companyLogo = CreateMedia("newshub/avatars/company_1", "https://res.cloudinary.com/demo/company_1.webp", daysOld: 90, bytes: 90_000, MediaFolder.Avatar);

        var mediaFiles = new List<MediaFile>
        {
            orphan1, orphan2, recentUnreferenced, draftCover, bodyUrlMatch, bodyPublicIdMatch, userAvatar, companyLogo
        };

        var articles = new List<Article>
        {
            new()
            {
                Id = Guid.NewGuid(),
                AuthorId = Guid.NewGuid(),
                Title = "Draft with cover and images",
                Slug = "draft-with-cover",
                Status = ArticleStatus.Draft,
                CoverImageId = draftCover.Id,
                ContentHtml = $"<p>Intro</p><img src=\"{bodyUrlMatch.Url}\" /><img src=\"https://res.cloudinary.com/demo/w_800,f_auto/{bodyPublicIdMatch.PublicId}.webp\" />"
            }
        };

        var users = new List<User>
        {
            new()
            {
                Id = Guid.NewGuid(),
                Email = "reader@newshub.vn",
                PasswordHash = "hash",
                FullName = "Độc giả",
                AvatarUrl = userAvatar.Url
            }
        };

        var companies = new List<Company>
        {
            new()
            {
                Id = Guid.NewGuid(),
                Name = "Tòa soạn A",
                Code = "toasoan-a",
                TaxCode = "0101234567",
                OwnerId = users[0].Id,
                AvatarUrl = companyLogo.Url
            }
        };

        _cloudinaryMock
            .Setup(c => c.DeleteImageAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var job = CreateJob(mediaFiles, articles, users, companies);

        // Act
        var result = await job.ExecuteAsync();

        // Assert
        Assert.Equal(2, result.DeletedCount);
        Assert.Equal(2, result.SkippedInUseCount);
        Assert.Equal(0, result.FailedCount);
        Assert.Equal(600_000, result.FreedBytes);

        Assert.DoesNotContain(mediaFiles, m => m.Id == orphan1.Id);
        Assert.DoesNotContain(mediaFiles, m => m.Id == orphan2.Id);
        Assert.Contains(mediaFiles, m => m.Id == recentUnreferenced.Id);
        Assert.Contains(mediaFiles, m => m.Id == draftCover.Id);
        Assert.Contains(mediaFiles, m => m.Id == bodyUrlMatch.Id);
        Assert.Contains(mediaFiles, m => m.Id == bodyPublicIdMatch.Id);
        Assert.Contains(mediaFiles, m => m.Id == userAvatar.Id);
        Assert.Contains(mediaFiles, m => m.Id == companyLogo.Id);

        _cloudinaryMock.Verify(c => c.DeleteImageAsync(orphan1.PublicId, It.IsAny<CancellationToken>()), Times.Once);
        _cloudinaryMock.Verify(c => c.DeleteImageAsync(orphan2.PublicId, It.IsAny<CancellationToken>()), Times.Once);
        _cloudinaryMock.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ExecuteAsync_WhenCloudinaryDeleteFailsOrThrows_ShouldKeepDbRecordAndContinueOtherFiles()
    {
        // Arrange
        var failingMedia = CreateMedia("newshub/body/fail_1", "https://res.cloudinary.com/demo/fail_1.webp", daysOld: 40, bytes: 100_000);
        var throwingMedia = CreateMedia("newshub/body/throw_2", "https://res.cloudinary.com/demo/throw_2.webp", daysOld: 41, bytes: 100_000);
        var successMedia = CreateMedia("newshub/body/ok_3", "https://res.cloudinary.com/demo/ok_3.webp", daysOld: 42, bytes: 300_000);

        var mediaFiles = new List<MediaFile> { failingMedia, throwingMedia, successMedia };

        _cloudinaryMock
            .Setup(c => c.DeleteImageAsync(failingMedia.PublicId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _cloudinaryMock
            .Setup(c => c.DeleteImageAsync(throwingMedia.PublicId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("Cloudinary timeout"));
        _cloudinaryMock
            .Setup(c => c.DeleteImageAsync(successMedia.PublicId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var job = CreateJob(mediaFiles);

        // Act
        var result = await job.ExecuteAsync();

        // Assert
        Assert.Equal(3, result.ScannedCount);
        Assert.Equal(1, result.DeletedCount);
        Assert.Equal(2, result.FailedCount);
        Assert.Equal(300_000, result.FreedBytes);

        Assert.Contains(mediaFiles, m => m.Id == failingMedia.Id);
        Assert.Contains(mediaFiles, m => m.Id == throwingMedia.Id);
        Assert.DoesNotContain(mediaFiles, m => m.Id == successMedia.Id);
    }
}
