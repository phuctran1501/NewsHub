namespace NewsHub.Infrastructure.Jobs;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NewsHub.Application.Features.Articles.Constants;
using NewsHub.Infrastructure.Persistence;
using NewsHub.Infrastructure.Services;
using StackExchange.Redis;

/// <summary>
/// Hangfire Recurring Job chạy định kỳ mỗi 5 phút để đồng bộ lượt xem tích lũy từ Redis buffer vào PostgreSQL.
/// Sử dụng Redis Lua Script nguyên tử để loại bỏ hoàn toàn Race Condition (Lost Update) giữa bước đọc/xóa buffer
/// và xóa phần tử khỏi Dirty Set khi có traffic đồng thời cao.
/// </summary>
public class SyncArticleViewsJob
{
    /// <summary>
    /// Script nguyên tử: đọc và xóa views_buffer đồng thời gỡ articleId khỏi dirty_views set trong 1 thao tác duy nhất.
    /// Bất kỳ lượt xem mới nào đến SAU script sẽ tự động thêm lại articleId vào dirty_views cho chu kỳ tiếp theo.
    /// KEYS[1] = bufferKey, KEYS[2] = dirtyViewsSetKey, ARGV[1] = articleId
    /// </summary>
    public const string PopAndDequeueLuaScript = """
        local val = redis.call('GET', KEYS[1])
        redis.call('DEL', KEYS[1])
        redis.call('SREM', KEYS[2], ARGV[1])
        return val
        """;

    /// <summary>
    /// Script nguyên tử khôi phục buffer khi ghi PostgreSQL thất bại:
    /// cộng trả delta vào views_buffer và đưa articleId trở lại dirty_views set.
    /// KEYS[1] = bufferKey, KEYS[2] = dirtyViewsSetKey, ARGV[1] = viewsDelta, ARGV[2] = articleId
    /// </summary>
    public const string RestoreBufferLuaScript = """
        redis.call('INCRBY', KEYS[1], tonumber(ARGV[1]))
        redis.call('SADD', KEYS[2], ARGV[2])
        return 1
        """;

    private readonly IConnectionMultiplexer _connectionMultiplexer;
    private readonly NewsHubDbContext _dbContext;
    private readonly ILogger<SyncArticleViewsJob> _logger;
    private readonly RedisOptions _options;

    public SyncArticleViewsJob(
        IConnectionMultiplexer connectionMultiplexer,
        NewsHubDbContext dbContext,
        IOptions<RedisOptions> redisOptions,
        ILogger<SyncArticleViewsJob> logger)
    {
        _connectionMultiplexer = connectionMultiplexer;
        _dbContext = dbContext;
        _logger = logger;
        _options = redisOptions.Value;
    }

    private string BuildKey(string key) => $"{_options.InstanceName}{key}";

    protected virtual async Task IncrementArticleViewCountAsync(
        Guid articleId,
        long viewsDelta,
        CancellationToken cancellationToken)
    {
        await _dbContext.Articles
            .Where(a => a.Id == articleId)
            .ExecuteUpdateAsync(s => s.SetProperty(a => a.ViewCount, a => a.ViewCount + viewsDelta), cancellationToken);
    }

    public async Task ExecuteAsync(CancellationToken cancellationToken = default)
    {
        if (!_connectionMultiplexer.IsConnected)
        {
            _logger.LogWarning("Redis chưa kết nối, bỏ qua tác vụ SyncArticleViewsJob");
            return;
        }

        var db = _connectionMultiplexer.GetDatabase();
        var dirtyViewsSetKey = (RedisKey)BuildKey(ArticleCacheKeys.DirtyViewsSet);
        var dirtyArticleIds = await db.SetMembersAsync(dirtyViewsSetKey);

        if (dirtyArticleIds.Length == 0)
        {
            return;
        }

        _logger.LogInformation("Bắt đầu đồng bộ lượt xem cho {Count} bài viết từ Redis về PostgreSQL", dirtyArticleIds.Length);

        foreach (var redisValue in dirtyArticleIds)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                break;
            }

            var rawArticleId = redisValue.ToString();
            if (!Guid.TryParse(rawArticleId, out var articleId))
            {
                await db.SetRemoveAsync(dirtyViewsSetKey, redisValue);
                continue;
            }

            var bufferKey = (RedisKey)BuildKey(ArticleCacheKeys.ViewsBuffer(articleId));

            var poppedResult = await db.ScriptEvaluateAsync(
                PopAndDequeueLuaScript,
                [bufferKey, dirtyViewsSetKey],
                [redisValue]);

            var poppedStr = poppedResult.IsNull ? null : poppedResult.ToString();
            if (long.TryParse(poppedStr, out var viewsDelta) && viewsDelta > 0)
            {
                try
                {
                    await IncrementArticleViewCountAsync(articleId, viewsDelta, cancellationToken);
                    _logger.LogDebug("Đã cộng {Delta} views cho ArticleId: {ArticleId}", viewsDelta, articleId);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Lỗi khi cập nhật view_count cho ArticleId: {ArticleId}. Khôi phục nguyên tử về Redis.", articleId);

                    await db.ScriptEvaluateAsync(
                        RestoreBufferLuaScript,
                        [bufferKey, dirtyViewsSetKey],
                        [viewsDelta, redisValue]);
                }
            }
        }

        _logger.LogInformation("Hoàn tất tác vụ SyncArticleViewsJob");
    }
}
