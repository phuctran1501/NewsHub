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
            var resolvedTags = await FindOrCreateTagsAsync(missingNormalized, cancellationToken);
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
            await InvalidateTrendingCacheAsync(cancellationToken);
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

        var resolvedTags = await FindOrCreateTagsAsync(toAttach, cancellationToken);
        var addedAny = false;

        foreach (var item in toAttach)
        {
            if (!resolvedTags.TryGetValue(item.Slug, out var tag))
            {
                continue;
            }

            dbContext.ArticleTags.Add(new ArticleTag
            {
                ArticleId = articleId,
                TagId = tag.Id,
                IsAiAssigned = true,
                CreatedAt = DateTimeOffset.UtcNow
            });

            tag.UsageCount += 1;
            addedAny = true;
        }

        if (addedAny)
        {
            try
            {
                await dbContext.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException ex) when (ex.IsUniqueConstraintViolation())
            {
                // Tránh lỗi nếu có 2 job AI chạy đồng thời gắn trùng (ArticleId, TagId)
                logger?.LogWarning(ex, "Phát hiện trùng khóa khi đồng bộ AI tags cho ArticleId {ArticleId}.", articleId);
            }

            await InvalidateTrendingCacheAsync(cancellationToken);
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

        await InvalidateTrendingCacheAsync(cancellationToken);
    }

    private async Task<Dictionary<string, Tag>> FindOrCreateTagsAsync(
        IReadOnlyList<(string Name, string Slug)> items,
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
        catch (DbUpdateException ex) when (ex.IsUniqueConstraintViolation())
        {
            // Xử lý race condition nếu một request/job song song vừa tạo tag có cùng slug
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

            // Tạo từng tag còn thực sự thiếu sau khi nạp lại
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

    private async Task InvalidateTrendingCacheAsync(CancellationToken cancellationToken)
    {
        if (cacheService is null)
        {
            return;
        }

        try
        {
            await cacheService.RemoveAsync(TagCacheKeys.Trending(10), cancellationToken);
            await cacheService.RemoveAsync(TagCacheKeys.Trending(15), cancellationToken);
        }
        catch (Exception ex)
        {
            logger?.LogWarning(ex, "Không thể xóa cache trending tags trên Redis.");
        }
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();
}
