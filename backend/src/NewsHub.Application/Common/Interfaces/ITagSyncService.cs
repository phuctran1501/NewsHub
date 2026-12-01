namespace NewsHub.Application.Common.Interfaces;

using NewsHub.Application.Features.Tags.DTOs;

/// <summary>
/// Dịch vụ chuẩn hóa và đồng bộ thẻ dòng sự kiện (Tag) cho bài viết (thủ công và AI).
/// </summary>
public interface ITagSyncService
{
    /// <summary>
    /// Đồng bộ danh sách thẻ do tác giả nhập vào bài viết (không trùng lặp, tự động sinh slug, cập nhật UsageCount).
    /// Giữ nguyên các thẻ AI đã gắn nếu không trùng; nếu trùng với thẻ AI thì nâng cấp thành thẻ thủ công.
    /// </summary>
    Task<IReadOnlyList<TagSummaryDto>> SyncManualTagsAsync(
        Guid articleId,
        IEnumerable<string>? rawTags,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Tự động đồng bộ các thẻ do AI trích xuất vào bảng tags và article_tags (IsAiAssigned = true)
    /// mà không ghi đè hoặc xóa các thẻ do tác giả tự gắn.
    /// </summary>
    Task SyncAiTagsAsync(
        Guid articleId,
        IEnumerable<string>? extractedTags,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Giảm UsageCount an toàn (>= 0) của tất cả các thẻ đang gắn trên bài viết trước khi xóa bài viết.
    /// </summary>
    Task DecrementUsageCountsForArticleAsync(
        Guid articleId,
        CancellationToken cancellationToken = default);
}
