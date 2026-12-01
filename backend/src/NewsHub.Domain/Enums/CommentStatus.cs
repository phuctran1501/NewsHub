namespace NewsHub.Domain.Enums;

/// <summary>
/// Trạng thái hiển thị và kiểm duyệt của một bình luận độc giả.
/// </summary>
public enum CommentStatus
{
    Visible = 1,
    PendingModeration = 2,
    Hidden = 3
}

/// <summary>
/// Hành động kiểm duyệt bình luận của Quản trị viên hoặc Chủ Tòa soạn.
/// </summary>
public enum CommentModerationAction
{
    Approve = 1,
    Hide = 2
}
