using Microsoft.EntityFrameworkCore;
using NewsHub.Application.Features.Ai.DTOs;
using NewsHub.Domain.Entities;
using Pgvector;

namespace NewsHub.Application.Common.Interfaces;

public interface IApplicationDbContext
{
    DbSet<User> Users { get; }
    DbSet<RefreshToken> RefreshTokens { get; }
    DbSet<MediaFile> MediaFiles { get; }
    DbSet<Category> Categories { get; }
    DbSet<Tag> Tags { get; }
    DbSet<Article> Articles { get; }
    DbSet<ArticleCategory> ArticleCategories { get; }
    DbSet<ArticleTag> ArticleTags { get; }
    DbSet<Comment> Comments { get; }
    DbSet<CommentReport> CommentReports { get; }
    DbSet<ArticleReport> ArticleReports { get; }
    DbSet<ReadingHistory> ReadingHistories { get; }
    DbSet<UserBookmark> UserBookmarks { get; }
    DbSet<Company> Companies { get; }
    DbSet<CompanyMember> CompanyMembers { get; }
    DbSet<CompanyRequest> CompanyRequests { get; }
    DbSet<CompanyFollower> CompanyFollowers { get; }
    DbSet<Notification> Notifications { get; }
    DbSet<AiSummary> AiSummaries { get; }
    DbSet<ArticleEmbedding> ArticleEmbeddings { get; }
    DbSet<ContactMessage> ContactMessages { get; }

    Task<IReadOnlyList<SemanticSearchResultDto>> SearchArticlesByEmbeddingAsync(
        Vector embedding,
        int limit,
        double minSimilarity = 0.5,
        CancellationToken cancellationToken = default);

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
