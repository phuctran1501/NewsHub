namespace NewsHub.Application.Features.Tags.Services;

using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NewsHub.Application.Common.Extensions;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Application.Features.Tags.Constants;
using NewsHub.Application.Features.Tags.DTOs;
using NewsHub.Domain.Common;
using NewsHub.Domain.Entities;

public sealed partial class TagSyncService(
    IApplicationDbContext dbContext,
    ICacheService? cacheService = null,
    ILogger<TagSyncService>? logger = null) : ITagSyncService
{
    private const int MaxTagsPerSync = 10;
    private const int MaxTagNameLength = 50;
    private const int MaxTagSlugLength = 60;

    public async Task EnsureTagsExistAsync(
        IEnumerable<string>? rawTags,
        CancellationToken cancellationToken = default)
    {
        var normalized = NormalizeTags(rawTags);
        if (normalized.Count == 0)
        {
            return;
        }

        await FindOrCreateTagsAsync(normalized, allowRaceConditionRetry: true, cancellationToken);
    }

    public async Task<IReadOnlyList<TagSummaryDto>> SyncManualTagsAsync(
        Guid articleId,
        IEnumerable<string>? rawTags,
        CancellationToken cancellationToken = default)
    {
        var normalized = NormalizeTags(rawTags);
        var desiredSlugs = normalized.Select(t => t.Slug).ToHashSet(StringComparer.OrdinalIgnoreCase);

        var existingLinks = await dbContext.ArticleTags
            .Include(at => at.Tag)
            .Where(at => at.ArticleId == articleId)
            .ToListAsync(cancellationToken);

        var hasChanges = false;

        // 1. Gỡ các thẻ thủ công không còn nằm trong danh sách mới
        var linksToRemove = existingLinks
            .Where(at => !at.IsAiAssigned && at.Tag != null && !desiredSlugs.Contains(at.Tag.Slug))
            .ToList();

        foreach (var link in linksToRemove)
        {
            dbContext.ArticleTags.Remove(link);
            if (link.Tag != null)
            {
                link.Tag.UsageCount = Math.Max(0, link.Tag.UsageCount - 1);
            }
            existingLinks.Remove(link);
            hasChanges = true;
        }

        // 2. Xử lý các thẻ mới hoặc nâng cấp thẻ AI thành thẻ thủ công nếu trùng slug
        var existingBySlug = existingLinks
            .Where(at => at.Tag != null)
            .ToDictionary(at => at.Tag!.Slug, StringComparer.OrdinalIgnoreCase);

        var missingNormalized = new List<(string Name, string Slug)>();
        foreach (var item in normalized)
        {
            if (existingBySlug.TryGetValue(item.Slug, out var existingLink))
            {
                if (existingLink.IsAiAssigned)
                {
                    existingLink.IsAiAssigned = false;
                    hasChanges = true;
                }
            }
            else
            {
                missingNormalized.Add(item);
            }
        }

        if (missingNormalized.Count > 0)
        {
            // Lưu ý: EnsureTagsExistAsync đã tạo Tag ngoài transaction để tránh 25P02 trên PostgreSQL.
            // allowRaceConditionRetry = false để không chạy query sau lỗi SQL bên trong transaction đang mở.
            var resolvedTags = await FindOrCreateTagsAsync(missingNormalized, allowRaceConditionRetry: false, cancellationToken);
            foreach (var item in missingNormalized)
            {
                if (!resolvedTags.TryGetValue(item.Slug, out var tag))
                {
                    continue;
                }

                var newLink = new ArticleTag
                {
                    ArticleId = articleId,
                    TagId = tag.Id,
                    IsAiAssigned = false,
                    CreatedAt = DateTimeOffset.UtcNow,
                    Tag = tag
                };

                dbContext.ArticleTags.Add(newLink);
                tag.UsageCount += 1;
                existingLinks.Add(newLink);
                hasChanges = true;
            }
        }

        if (hasChanges)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return existingLinks
            .Where(at => at.Tag != null)
            .OrderBy(at => at.IsAiAssigned)
            .ThenBy(at => at.Tag!.Name)
            .Select(at => new TagSummaryDto(at.Tag!.Id, at.Tag.Name, at.Tag.Slug))
            .ToList();
    }

    public async Task SyncAiTagsAsync(
        Guid articleId,
        IEnumerable<string>? extractedTags,
        CancellationToken cancellationToken = default)
    {
        var normalized = NormalizeTags(extractedTags);
        if (normalized.Count == 0)
        {
            return;
        }

        var existingSlugs = (await dbContext.ArticleTags
            .AsNoTracking()
            .Where(at => at.ArticleId == articleId && at.Tag != null)
            .Select(at => at.Tag!.Slug)
            .ToListAsync(cancellationToken))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var toAttach = normalized
            .Where(t => !existingSlugs.Contains(t.Slug))
            .ToList();

        if (toAttach.Count == 0)
        {
            return;
        }

        var resolvedTags = await FindOrCreateTagsAsync(toAttach, allowRaceConditionRetry: true, cancellationToken);
        var addedLinks = new List<ArticleTag>();
        var incrementedTags = new List<Tag>();

        foreach (var item in toAttach)
        {
            if (!resolvedTags.TryGetValue(item.Slug, out var tag))
            {
                continue;
            }

            var link = new ArticleTag
            {
                ArticleId = articleId,
                TagId = tag.Id,
                IsAiAssigned = true,
                CreatedAt = DateTimeOffset.UtcNow
            };

            dbContext.ArticleTags.Add(link);
            addedLinks.Add(link);

            tag.UsageCount += 1;
            incrementedTags.Add(tag);
        }

        if (addedLinks.Count == 0)
        {
            return;
        }

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            await InvalidateTrendingCacheAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueConstraintViolation())
        {
            // Dọn sạch ChangeTracker để không làm ô nhiễm các thao tác SaveChangesAsync kế tiếp trong cùng DbContext scope
            RollbackPendingLinks(addedLinks, incrementedTags);
            logger?.LogWarning(ex, "Phát hiện trùng khóa khi đồng bộ AI tags cho ArticleId {ArticleId}.", articleId);
        }
        catch
        {
            RollbackPendingLinks(addedLinks, incrementedTags);
            throw;
        }
    }

    public async Task DecrementUsageCountsForArticleAsync(
        Guid articleId,
        CancellationToken cancellationToken = default)
    {
        var tagIds = await dbContext.ArticleTags
            .AsNoTracking()
            .Where(at => at.ArticleId == articleId)
            .Select(at => at.TagId)
            .ToListAsync(cancellationToken);

        if (tagIds.Count == 0)
        {
            return;
        }

        var tags = await dbContext.Tags
            .Where(t => tagIds.Contains(t.Id))
            .ToListAsync(cancellationToken);

        foreach (var tag in tags)
        {
            tag.UsageCount = Math.Max(0, tag.UsageCount - 1);
        }
    }

    public async Task InvalidateTrendingCacheAsync(CancellationToken cancellationToken = default)
    {
        if (cacheService is null)
        {
            return;
        }

        try
        {
            await cacheService.RemoveAsync(TagCacheKeys.TrendingTop15, cancellationToken);
        }
        catch (Exception ex)
        {
            logger?.LogWarning(ex, "Không thể xóa cache trending tags trên Redis.");
        }
    }

    private void RollbackPendingLinks(List<ArticleTag> addedLinks, List<Tag> incrementedTags)
    {
        foreach (var link in addedLinks)
        {
            dbContext.ArticleTags.Remove(link);
        }

        foreach (var tag in incrementedTags)
        {
            tag.UsageCount = Math.Max(0, tag.UsageCount - 1);
        }
    }

    private async Task<Dictionary<string, Tag>> FindOrCreateTagsAsync(
        IReadOnlyList<(string Name, string Slug)> items,
        bool allowRaceConditionRetry,
        CancellationToken cancellationToken)
    {
        var slugs = items.Select(i => i.Slug).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

        var existingTags = await dbContext.Tags
            .Where(t => slugs.Contains(t.Slug))
            .ToListAsync(cancellationToken);

        var tagMap = existingTags.ToDictionary(t => t.Slug, StringComparer.OrdinalIgnoreCase);

        var missing = items.Where(i => !tagMap.ContainsKey(i.Slug)).ToList();
        if (missing.Count == 0)
        {
            return tagMap;
        }

        var newlyCreated = new List<Tag>();
        foreach (var (name, slug) in missing)
        {
            var tag = new Tag
            {
                Name = name,
                Slug = slug,
                UsageCount = 0,
                CreatedAt = DateTimeOffset.UtcNow
            };
            dbContext.Tags.Add(tag);
            newlyCreated.Add(tag);
        }

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            foreach (var tag in newlyCreated)
            {
                tagMap[tag.Slug] = tag;
            }
        }
        catch (DbUpdateException ex) when (allowRaceConditionRetry && ex.IsUniqueConstraintViolation())
        {
            // Xử lý race condition ngoài transaction: gỡ entity Added rồi nạp lại từ DB
            logger?.LogWarning(ex, "Race condition khi tạo mới Tag theo slug. Đang nạp lại từ DB.");

            foreach (var tag in newlyCreated)
            {
                dbContext.Tags.Remove(tag);
            }

            var persistedTags = await dbContext.Tags
                .Where(t => slugs.Contains(t.Slug))
                .ToListAsync(cancellationToken);

            foreach (var tag in persistedTags)
            {
                tagMap[tag.Slug] = tag;
            }

            foreach (var (name, slug) in missing)
            {
                if (tagMap.ContainsKey(slug))
                {
                    continue;
                }

                var retryTag = new Tag
                {
                    Name = name,
                    Slug = slug,
                    UsageCount = 0,
                    CreatedAt = DateTimeOffset.UtcNow
                };
                dbContext.Tags.Add(retryTag);
                try
                {
                    await dbContext.SaveChangesAsync(cancellationToken);
                    tagMap[retryTag.Slug] = retryTag;
                }
                catch (DbUpdateException retryEx) when (retryEx.IsUniqueConstraintViolation())
                {
                    dbContext.Tags.Remove(retryTag);
                    var existing = await dbContext.Tags
                        .FirstOrDefaultAsync(t => t.Slug == slug, cancellationToken);
                    if (existing != null)
                    {
                        tagMap[existing.Slug] = existing;
                    }
                }
            }
        }
        catch
        {
            foreach (var tag in newlyCreated)
            {
                dbContext.Tags.Remove(tag);
            }
            throw;
        }

        return tagMap;
    }

    public static IReadOnlyList<(string Name, string Slug)> NormalizeTags(IEnumerable<string>? rawTags)
    {
        if (rawTags is null)
        {
            return [];
        }

        var result = new List<(string Name, string Slug)>();
        var seenSlugs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var raw in rawTags)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                continue;
            }

            var cleaned = WhitespaceRegex().Replace(raw.Trim().TrimStart('#').Trim(), " ");
            if (cleaned.Length < 2)
            {
                continue;
            }

            if (cleaned.Length > MaxTagNameLength)
            {
                cleaned = cleaned[..MaxTagNameLength].Trim();
            }

            var slug = SlugHelper.GenerateSlug(cleaned, MaxTagSlugLength);
            if (string.IsNullOrWhiteSpace(slug))
            {
                continue;
            }

            if (seenSlugs.Add(slug))
            {
                result.Add((cleaned, slug));
                if (result.Count >= MaxTagsPerSync)
                {
                    break;
                }
            }
        }

        return result;
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();
}
