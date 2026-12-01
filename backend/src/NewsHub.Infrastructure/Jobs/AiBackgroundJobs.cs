namespace NewsHub.Infrastructure.Jobs;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Application.Common.Models;
using NewsHub.Application.Features.Articles.Constants;
using NewsHub.Domain.Entities;
using NewsHub.Domain.Enums;
using Pgvector;

/// <summary>
/// Triển khai các tác vụ nền AI xử lý qua Hangfire (Hàng đợi: ai-summarize).
/// </summary>
public class AiBackgroundJobs(
    IApplicationDbContext dbContext,
    IAiService aiService,
    INotificationService notificationService,
    ILogger<AiBackgroundJobs> logger,
    ITagSyncService? tagSyncService = null,
    ICacheService? cacheService = null) : IAiBackgroundJobs
{
    public async Task GenerateArticleSummaryAsync(Guid articleId, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("Bắt đầu tác vụ nền tạo tóm tắt AI cho ArticleId: {ArticleId}", articleId);

        var article = await dbContext.Articles
            .FirstOrDefaultAsync(a => a.Id == articleId, cancellationToken);

        if (article == null || article.Status != ArticleStatus.Published)
        {
            logger.LogWarning("Bài viết {ArticleId} không tồn tại hoặc chưa xuất bản. Bỏ qua tạo tóm tắt AI.", articleId);
            return;
        }

        try
        {
            var plainTextContent = StripHtmlTags(article.ContentHtml);

            var summaryResult = await aiService.GenerateSummaryAndSentimentAsync(
                article.Title,
                plainTextContent,
                cancellationToken);

            var sentiment = summaryResult.Sentiment switch
            {
                "Positive" => ArticleSentiment.Positive,
                "Negative" => ArticleSentiment.Negative,
                "Mixed" => ArticleSentiment.Mixed,
                _ => ArticleSentiment.Neutral
            };

            var existingSummary = await dbContext.AiSummaries
                .FirstOrDefaultAsync(s => s.ArticleId == articleId, cancellationToken);

            if (existingSummary != null)
            {
                existingSummary.BulletPoints = summaryResult.BulletPoints.ToList();
                existingSummary.Sentiment = sentiment;
                existingSummary.ExtractedTags = summaryResult.ExtractedTags.ToList();
                existingSummary.ConfidenceScore = summaryResult.ConfidenceScore;
                existingSummary.AiModel = summaryResult.AiModel;
                existingSummary.ProcessedAt = DateTimeOffset.UtcNow;
            }
            else
            {
                var newSummary = new AiSummary
                {
                    Id = Guid.CreateVersion7(),
                    ArticleId = articleId,
                    BulletPoints = summaryResult.BulletPoints.ToList(),
                    Sentiment = sentiment,
                    ExtractedTags = summaryResult.ExtractedTags.ToList(),
                    ConfidenceScore = summaryResult.ConfidenceScore,
                    AiModel = summaryResult.AiModel,
                    ProcessedAt = DateTimeOffset.UtcNow
                };
                dbContext.AiSummaries.Add(newSummary);
            }

            await dbContext.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Đã lưu bản tóm tắt AI thành công cho bài viết {ArticleId}", articleId);

            // 0. Tự động đồng bộ ExtractedTags vào bảng tags và article_tags (IsAiAssigned = true, không trùng lặp)
            if (tagSyncService is not null && summaryResult.ExtractedTags.Count > 0)
            {
                try
                {
                    await tagSyncService.SyncAiTagsAsync(article.Id, summaryResult.ExtractedTags, cancellationToken);
                    if (cacheService is not null)
                    {
                        await cacheService.RemoveAsync(ArticleCacheKeys.ArticleSlug(article.Slug), cancellationToken);
                        await cacheService.RemoveAsync(ArticleCacheKeys.ArticleDetail(article.Id), cancellationToken);
                    }
                }
                catch (Exception ex)
                {
                    logger.LogWarning(ex, "Lỗi khi đồng bộ AI ExtractedTags cho bài viết {ArticleId}", articleId);
                }
            }

            // 1. Đẩy sự kiện SignalR trực tiếp
            try
            {
                await notificationService.NotifyAiSummaryCompletedAsync(
                    article.AuthorId,
                    article.Id,
                    summaryResult.Sentiment,
                    summaryResult.BulletPoints.ToArray(),
                    cancellationToken);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Lỗi khi bắn sự kiện SignalR AiSummaryCompleted cho tác giả {AuthorId}", article.AuthorId);
            }

            // 2. Gửi thông báo lưu DB cá nhân qua SendToUserAsync
            try
            {
                var notification = new NotificationDto(
                    Guid.CreateVersion7(),
                    NotificationType.AiSummaryCompleted,
                    "Bản tóm tắt AI đã sẵn sàng",
                    $"Bài viết '{article.Title}' đã được AI tóm tắt xong với sắc thái {summaryResult.Sentiment}.",
                    article.Id,
                    $"/articles/{article.Slug}");

                await notificationService.SendToUserAsync(article.AuthorId, notification, cancellationToken);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Lỗi khi lưu thông báo AI cho tác giả {AuthorId}", article.AuthorId);
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Lỗi trong quá trình tạo tóm tắt AI cho bài viết {ArticleId}", articleId);
            throw; // Ném lại để Hangfire kích hoạt cơ chế retry tự động
        }
    }

    public async Task GenerateArticleEmbeddingAsync(Guid articleId, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("Bắt đầu tác vụ nền sinh vector nhúng NLP cho ArticleId: {ArticleId}", articleId);

        var article = await dbContext.Articles
            .Include(a => a.ArticleCategories)
                .ThenInclude(ac => ac.Category)
            .FirstOrDefaultAsync(a => a.Id == articleId, cancellationToken);

        if (article == null || article.Status != ArticleStatus.Published)
        {
            logger.LogWarning("Bài viết {ArticleId} không tồn tại hoặc chưa xuất bản. Bỏ qua sinh vector nhúng.", articleId);
            return;
        }

        try
        {
            var plainTextContent = StripHtmlTags(article.ContentHtml);
            var snippet = plainTextContent.Length > 1200 ? plainTextContent[..1200] : plainTextContent;
            var categoryNames = article.ArticleCategories
                .Where(ac => ac.Category != null)
                .Select(ac => ac.Category!.Name)
                .Distinct()
                .ToList();

            var categoryPrefix = categoryNames.Count > 0
                ? $"Chuyên mục: {string.Join(", ", categoryNames)}. "
                : string.Empty;

            var textToEmbed = $"{categoryPrefix}{article.Title}. {snippet}".Trim();

            var embeddingArray = await aiService.GenerateEmbeddingAsync(
                textToEmbed,
                EmbeddingTaskType.RetrievalDocument,
                article.Title,
                cancellationToken);

            var vector = new Vector(embeddingArray);

            var existingEmbedding = await dbContext.ArticleEmbeddings
                .FirstOrDefaultAsync(e => e.ArticleId == articleId, cancellationToken);

            if (existingEmbedding != null)
            {
                existingEmbedding.Embedding = vector;
                existingEmbedding.UpdatedAt = DateTimeOffset.UtcNow;
            }
            else
            {
                var newEmbedding = new ArticleEmbedding
                {
                    Id = Guid.CreateVersion7(),
                    ArticleId = articleId,
                    Embedding = vector,
                    UpdatedAt = DateTimeOffset.UtcNow
                };
                dbContext.ArticleEmbeddings.Add(newEmbedding);
            }

            await dbContext.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Đã lưu vector nhúng pgvector thành công cho bài viết {ArticleId}", articleId);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Lỗi trong quá trình sinh vector nhúng cho bài viết {ArticleId}", articleId);
            throw; // Ném lại để Hangfire kích hoạt retry
        }
    }

    public Task BackfillMissingArticleAiAsync(int batchSize = 10, CancellationToken cancellationToken = default) =>
        BackfillMissingArticleAiCoreAsync(batchSize, TimeSpan.FromSeconds(2), cancellationToken);

    public async Task BackfillMissingArticleAiCoreAsync(
        int batchSize,
        TimeSpan delayBetweenCalls,
        CancellationToken cancellationToken = default)
    {
        var clampedBatchSize = Math.Clamp(batchSize, 1, 20);
        logger.LogInformation("Bắt đầu Hangfire Batch Job Backfill AI (batchSize={BatchSize})", clampedBatchSize);

        var candidates = await dbContext.Articles
            .AsNoTracking()
            .Where(a => a.Status == ArticleStatus.Published &&
                        (!dbContext.AiSummaries.Any(s => s.ArticleId == a.Id) ||
                         !dbContext.ArticleEmbeddings.Any(e => e.ArticleId == a.Id)))
            .OrderByDescending(a => a.PublishedAt ?? a.CreatedAt)
            .Take(clampedBatchSize)
            .Select(a => new
            {
                a.Id,
                MissingSummary = !dbContext.AiSummaries.Any(s => s.ArticleId == a.Id),
                MissingEmbedding = !dbContext.ArticleEmbeddings.Any(e => e.ArticleId == a.Id)
            })
            .ToListAsync(cancellationToken);

        if (candidates.Count == 0)
        {
            logger.LogInformation("Không có bài viết Published nào thiếu AI Summary hoặc Embedding.");
            return;
        }

        var succeededSummaries = 0;
        var succeededEmbeddings = 0;

        foreach (var item in candidates)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                break;
            }

            if (item.MissingSummary)
            {
                try
                {
                    await GenerateArticleSummaryAsync(item.Id, cancellationToken);
                    succeededSummaries++;
                }
                catch (Exception ex)
                {
                    logger.LogWarning(ex, "Backfill AI Summary thất bại cho bài viết {ArticleId}, tiếp tục bài tiếp theo.", item.Id);
                }

                if (delayBetweenCalls > TimeSpan.Zero)
                {
                    await Task.Delay(delayBetweenCalls, cancellationToken);
                }
            }

            if (item.MissingEmbedding)
            {
                try
                {
                    await GenerateArticleEmbeddingAsync(item.Id, cancellationToken);
                    succeededEmbeddings++;
                }
                catch (Exception ex)
                {
                    logger.LogWarning(ex, "Backfill AI Embedding thất bại cho bài viết {ArticleId}, tiếp tục bài tiếp theo.", item.Id);
                }

                if (delayBetweenCalls > TimeSpan.Zero)
                {
                    await Task.Delay(delayBetweenCalls, cancellationToken);
                }
            }
        }

        logger.LogInformation(
            "Hoàn tất Backfill AI batch: xử lý {Total} bài (Summary={Summaries}, Embedding={Embeddings}).",
            candidates.Count,
            succeededSummaries,
            succeededEmbeddings);
    }

    private static string StripHtmlTags(string html)
    {
        if (string.IsNullOrWhiteSpace(html))
        {
            return string.Empty;
        }

        var text = System.Text.RegularExpressions.Regex.Replace(html, "<.*?>", " ");
        return System.Text.RegularExpressions.Regex.Replace(text, @"\s+", " ").Trim();
    }
}
