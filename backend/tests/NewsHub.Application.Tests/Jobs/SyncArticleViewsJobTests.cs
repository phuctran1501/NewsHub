namespace NewsHub.Application.Tests.Jobs;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using NewsHub.Infrastructure.Jobs;
using NewsHub.Infrastructure.Persistence;
using NewsHub.Infrastructure.Services;
using StackExchange.Redis;
using Xunit;

public class SyncArticleViewsJobTests
{
    private readonly Mock<IConnectionMultiplexer> _multiplexerMock = new();
    private readonly Mock<IDatabase> _databaseMock = new();
    private readonly Mock<ILogger<SyncArticleViewsJob>> _loggerMock = new();
    private readonly IOptions<RedisOptions> _options = Options.Create(new RedisOptions { InstanceName = "NewsHub:" });
    private readonly NewsHubDbContext _dummyDbContext;

    public SyncArticleViewsJobTests()
    {
        _multiplexerMock.Setup(m => m.IsConnected).Returns(true);
        _multiplexerMock.Setup(m => m.GetDatabase(It.IsAny<int>(), It.IsAny<object>())).Returns(_databaseMock.Object);

        var dbOptions = new DbContextOptionsBuilder<NewsHubDbContext>().Options;
        _dummyDbContext = new NewsHubDbContext(dbOptions);
    }

    private sealed class TestableSyncArticleViewsJob(
        IConnectionMultiplexer multiplexer,
        NewsHubDbContext dbContext,
        IOptions<RedisOptions> options,
        ILogger<SyncArticleViewsJob> logger,
        Func<Guid, long, CancellationToken, Task> onIncrementDb)
        : SyncArticleViewsJob(multiplexer, dbContext, options, logger)
    {
        protected override Task IncrementArticleViewCountAsync(Guid articleId, long viewsDelta, CancellationToken cancellationToken) =>
            onIncrementDb(articleId, viewsDelta, cancellationToken);
    }

    [Fact]
    public async Task ExecuteAsync_WhenDirtyArticlesExist_ShouldRunAtomicPopAndDequeueLuaScriptAndUpdateDb()
    {
        // Arrange
        var articleId = Guid.NewGuid();
        var updatedViews = new Dictionary<Guid, long>();

        _databaseMock
            .Setup(d => d.SetMembersAsync((RedisKey)"NewsHub:articles:dirty_views", CommandFlags.None))
            .ReturnsAsync([(RedisValue)articleId.ToString()]);

        _databaseMock
            .Setup(d => d.ScriptEvaluateAsync(
                SyncArticleViewsJob.PopAndDequeueLuaScript,
                It.Is<RedisKey[]>(keys => keys.Length == 2
                    && keys[0] == (RedisKey)$"NewsHub:article:{articleId}:views_buffer"
                    && keys[1] == (RedisKey)"NewsHub:articles:dirty_views"),
                It.Is<RedisValue[]>(vals => vals.Length == 1 && vals[0] == (RedisValue)articleId.ToString()),
                CommandFlags.None))
            .ReturnsAsync(RedisResult.Create((RedisValue)"15"));

        var job = new TestableSyncArticleViewsJob(
            _multiplexerMock.Object,
            _dummyDbContext,
            _options,
            _loggerMock.Object,
            (id, delta, _) =>
            {
                updatedViews[id] = delta;
                return Task.CompletedTask;
            });

        // Act
        await job.ExecuteAsync();

        // Assert
        Assert.Single(updatedViews);
        Assert.Equal(15, updatedViews[articleId]);
        _databaseMock.Verify(d => d.SetRemoveAsync(It.IsAny<RedisKey>(), It.IsAny<RedisValue>(), It.IsAny<CommandFlags>()), Times.Never);
    }

    [Fact]
    public async Task ExecuteAsync_WhenDbUpdateFails_ShouldRestoreBufferAndDirtySetAtomicallyViaLuaScript()
    {
        // Arrange
        var articleId = Guid.NewGuid();

        _databaseMock
            .Setup(d => d.SetMembersAsync((RedisKey)"NewsHub:articles:dirty_views", CommandFlags.None))
            .ReturnsAsync([(RedisValue)articleId.ToString()]);

        _databaseMock
            .Setup(d => d.ScriptEvaluateAsync(
                SyncArticleViewsJob.PopAndDequeueLuaScript,
                It.IsAny<RedisKey[]>(),
                It.IsAny<RedisValue[]>(),
                CommandFlags.None))
            .ReturnsAsync(RedisResult.Create((RedisValue)"7"));

        _databaseMock
            .Setup(d => d.ScriptEvaluateAsync(
                SyncArticleViewsJob.RestoreBufferLuaScript,
                It.Is<RedisKey[]>(keys => keys.Length == 2
                    && keys[0] == (RedisKey)$"NewsHub:article:{articleId}:views_buffer"
                    && keys[1] == (RedisKey)"NewsHub:articles:dirty_views"),
                It.Is<RedisValue[]>(vals => vals.Length == 2
                    && (long)vals[0] == 7
                    && vals[1] == (RedisValue)articleId.ToString()),
                CommandFlags.None))
            .ReturnsAsync(RedisResult.Create(1));

        var job = new TestableSyncArticleViewsJob(
            _multiplexerMock.Object,
            _dummyDbContext,
            _options,
            _loggerMock.Object,
            (_, _, _) => throw new InvalidOperationException("Simulated PostgreSQL error"));

        // Act
        await job.ExecuteAsync();

        // Assert
        _databaseMock.Verify(d => d.ScriptEvaluateAsync(
            SyncArticleViewsJob.RestoreBufferLuaScript,
            It.Is<RedisKey[]>(keys => keys[0] == (RedisKey)$"NewsHub:article:{articleId}:views_buffer"),
            It.Is<RedisValue[]>(vals => (long)vals[0] == 7 && vals[1] == (RedisValue)articleId.ToString()),
            CommandFlags.None), Times.Once);
    }

    [Fact]
    public async Task ExecuteAsync_WhenRedisOffline_ShouldExitSafelyWithoutTouchingDatabase()
    {
        // Arrange
        _multiplexerMock.Setup(m => m.IsConnected).Returns(false);
        var dbCalled = false;

        var job = new TestableSyncArticleViewsJob(
            _multiplexerMock.Object,
            _dummyDbContext,
            _options,
            _loggerMock.Object,
            (_, _, _) =>
            {
                dbCalled = true;
                return Task.CompletedTask;
            });

        // Act
        await job.ExecuteAsync();

        // Assert
        Assert.False(dbCalled);
        _databaseMock.Verify(d => d.SetMembersAsync(It.IsAny<RedisKey>(), It.IsAny<CommandFlags>()), Times.Never);
    }
}
