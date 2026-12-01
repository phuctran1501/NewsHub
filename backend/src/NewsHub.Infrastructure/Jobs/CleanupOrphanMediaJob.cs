namespace NewsHub.Infrastructure.Jobs;

using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NewsHub.Application.Common.Interfaces;

public sealed record CleanupOrphanMediaResult(
    int ScannedCount,
    int DeletedCount,
    int SkippedInUseCount,
    int FailedCount,
    long FreedBytes);

/// <summary>
/// Hangfire Recurring Job chạy định kỳ lúc 02:00 sáng Chủ Nhật hàng tuần để thu hồi dung lượng Cloudinary.
/// Chỉ xóa các bản ghi media_files tạo trước quá 30 ngày và KHÔNG được tham chiếu bởi:
/// Article.CoverImageId, Article.ContentHtml (theo Url hoặc PublicId), User.AvatarUrl, Company.AvatarUrl.
/// </summary>
public class CleanupOrphanMediaJob(
    IApplicationDbContext dbContext,
    ICloudinaryService cloudinaryService,
    ILogger<CleanupOrphanMediaJob> logger)
{
    public const string RecurringJobId = "cleanup-orphan-media";
    public const string WeeklySunday2AmCron = "0 2 * * 0";
    public const int DefaultRetentionDays = 30;
    public const int BatchSize = 50;

    [DisableConcurrentExecution(timeoutInSeconds: 3600)]
    public Task<CleanupOrphanMediaResult> ExecuteAsync(CancellationToken cancellationToken = default)
    {
        return ExecuteAsync(DefaultRetentionDays, cancellationToken);
    }

    public async Task<CleanupOrphanMediaResult> ExecuteAsync(
        int retentionDays,
        CancellationToken cancellationToken = default)
    {
        var effectiveRetentionDays = Math.Max(1, retentionDays);
        var cutoff = DateTimeOffset.UtcNow.AddDays(-effectiveRetentionDays);

        logger.LogInformation(
            "Bắt đầu tác vụ CleanupOrphanMediaJob: quét media_files tạo trước {Cutoff:O} ({RetentionDays} ngày).",
            cutoff,
            effectiveRetentionDays);

        var scannedCount = 0;
        var deletedCount = 0;
        var skippedInUseCount = 0;
        var failedCount = 0;
        long freedBytes = 0;

        // Con trỏ keyset (CreatedAt, Id) đảm bảo truy vấn SQL O(1) tham số,
        // không bị lệch trang khi xóa bản ghi và không phình mệnh đề NOT IN.
        DateTimeOffset? lastCreatedAt = null;
        Guid? lastId = null;

        while (!cancellationToken.IsCancellationRequested)
        {
            var query = dbContext.MediaFiles
                .Where(m => m.CreatedAt < cutoff
                            && !dbContext.Articles.Any(a => a.CoverImageId == m.Id)
                            && !dbContext.Users.Any(u => u.AvatarUrl == m.Url)
                            && !dbContext.Companies.Any(c => c.AvatarUrl == m.Url));

            if (lastCreatedAt.HasValue && lastId.HasValue)
            {
                var cursorCreatedAt = lastCreatedAt.Value;
                var cursorId = lastId.Value;
                query = query.Where(m =>
                    m.CreatedAt > cursorCreatedAt
                    || (m.CreatedAt == cursorCreatedAt && m.Id.CompareTo(cursorId) > 0));
            }

            var candidates = await query
                .OrderBy(m => m.CreatedAt)
                .ThenBy(m => m.Id)
                .Take(BatchSize)
                .ToListAsync(cancellationToken);

            if (candidates.Count == 0)
            {
                break;
            }

            var lastCandidate = candidates[^1];
            lastCreatedAt = lastCandidate.CreatedAt;
            lastId = lastCandidate.Id;

            foreach (var media in candidates)
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    break;
                }

                scannedCount++;

                var hasPublicId = !string.IsNullOrWhiteSpace(media.PublicId);
                var isUsedInArticleBody = await dbContext.Articles
                    .AsNoTracking()
                    .AnyAsync(
                        a => a.ContentHtml.Contains(media.Url)
                             || (hasPublicId && a.ContentHtml.Contains(media.PublicId)),
                        cancellationToken);

                if (isUsedInArticleBody)
                {
                    skippedInUseCount++;
                    continue;
                }

                try
                {
                    var deletedFromCloud = await cloudinaryService.DeleteImageAsync(media.PublicId, cancellationToken);
                    if (!deletedFromCloud)
                    {
                        failedCount++;
                        logger.LogWarning(
                            "Không thể xóa ảnh mồ côi trên Cloudinary (giữ lại DB): MediaId={MediaId}, PublicId={PublicId}",
                            media.Id,
                            media.PublicId);
                        continue;
                    }

                    dbContext.MediaFiles.Remove(media);
                    await dbContext.SaveChangesAsync(cancellationToken);

                    deletedCount++;
                    freedBytes += media.Bytes;
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    if (dbContext is DbContext efDbContext)
                    {
                        var entry = efDbContext.Entry(media);
                        if (entry.State == EntityState.Deleted)
                        {
                            entry.State = EntityState.Unchanged;
                        }
                    }

                    failedCount++;
                    logger.LogError(
                        ex,
                        "Lỗi khi dọn dẹp ảnh mồ côi MediaId={MediaId}, PublicId={PublicId}. Bỏ qua và tiếp tục.",
                        media.Id,
                        media.PublicId);
                }
            }
        }

        var freedMb = freedBytes / (1024.0 * 1024.0);
        logger.LogInformation(
            "Hoàn tất CleanupOrphanMediaJob: Đã quét={Scanned}, Đã xóa={Deleted}, Bỏ qua (đang dùng)={Skipped}, Lỗi={Failed}, Dung lượng giải phóng={FreedBytes} bytes ({FreedMb:F2} MB).",
            scannedCount,
            deletedCount,
            skippedInUseCount,
            failedCount,
            freedBytes,
            freedMb);

        return new CleanupOrphanMediaResult(
            scannedCount,
            deletedCount,
            skippedInUseCount,
            failedCount,
            freedBytes);
    }
}
