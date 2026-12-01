namespace NewsHub.Application.Features.Tags.Constants;

public static class TagCacheKeys
{
    /// <summary>
    /// Một key duy nhất lưu Top 15 thẻ sự kiện nổi bật nhất trong 7 ngày qua (TTL 1h).
    /// Các request với limit nhỏ hơn (1..15) cắt trực tiếp từ danh sách đã cache trên RAM.
    /// </summary>
    public const string TrendingTop15 = "tags:trending:top15";
}
