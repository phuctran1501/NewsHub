namespace NewsHub.Application.Features.Categories.Constants;

/// <summary>
/// Danh sách khóa nhóm chuyên mục lớn hợp lệ dùng cho Mega Menu và bộ lọc danh mục.
/// </summary>
public static class CategoryGroupKeys
{
    public const string ThoiSuXaHoi = "thoi-su-xa-hoi";
    public const string KinhTeCongNghe = "kinh-te-cong-nghe";
    public const string DoiSongTriThuc = "doi-song-tri-thuc";
    public const string VanHoaTheThao = "van-hoa-the-thao";

    public static readonly IReadOnlySet<string> Allowed = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        ThoiSuXaHoi,
        KinhTeCongNghe,
        DoiSongTriThuc,
        VanHoaTheThao,
    };

    public static bool IsValid(string? groupKey) =>
        !string.IsNullOrWhiteSpace(groupKey) && Allowed.Contains(groupKey.Trim());
}
