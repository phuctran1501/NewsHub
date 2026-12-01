namespace NewsHub.Application.Common.Interfaces;

using NewsHub.Application.Features.Tags.DTOs;

/// <summary>
/// Dịch vụ chuẩn hóa và đồng bộ thẻ dòng sự kiện (Tag) cho bài viết (thủ công và AI).
/// </summary>
public interface ITagSyncService
{
    /// <summary>
    /// Đảm bảo toàn bộ các thẻ Tag trong danh sách đã tồn tại trong bảng tags (chạy NGOÀI transaction
    /// để xử lý an toàn race condition unique constraint 23505 mà không làm abort PostgreSQL transaction).
    /// </summary>
    Task EnsureTagsExistAsync(
        IEnumerable<string>? rawTags,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Đồng bộ danh sách thẻ do tác giả nhập vào bài viết (không trùng lặp, tự động sinh slug, cập nhật UsageCount).
    /// Giữ nguyên các thẻ AI đã gắn nếu không trùng; nếu trùng với thẻ AI thì nâng cấp thành thẻ thủ công.
    /// Lưu ý: Caller nên gọi <see cref="InvalidateTrendingCacheAsync"/> SAU khi transaction đã commit.
    /// </summary>
    Task<IReadOnlyList<TagSummaryDto>> SyncManualTagsAsync(
        Guid articleId,
        IEnumerable<string>? rawTags,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Tự động đồng bộ các thẻ do AI trích xuất vào bảng tags và article_tags (IsAiAssigned = true)
    /// mà không ghi đè hoặc xóa các thẻ do tác giả tự gắn. Đảm bảo dọn sạch ChangeTracker nếu gặp lỗi.
    /// </summary>
    Task SyncAiTagsAsync(
        Guid articleId,
        IEnumerable<string>? extractedTags,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Giảm UsageCount an toàn (>= 0) của tất cả các thẻ đang gắn trên bài viết trước khi xóa bài viết.
    /// Lưu ý: Caller nên gọi <see cref="InvalidateTrendingCacheAsync"/> SAU khi SaveChangesAsync thành công.
    /// </summary>
    Task DecrementUsageCountsForArticleAsync(
        Guid articleId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Xóa cache Redis của danh sách Trending Tags sau khi thay đổi đã commit thành công xuống DB.
    /// </summary>
    Task InvalidateTrendingCacheAsync(CancellationToken cancellationToken = default);
}
