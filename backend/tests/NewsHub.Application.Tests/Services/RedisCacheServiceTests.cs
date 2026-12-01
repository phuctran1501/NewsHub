using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using NewsHub.Infrastructure.Services;
using StackExchange.Redis;
using Xunit;

namespace NewsHub.Application.Tests.Services;

public class RedisCacheServiceTests
{
    private readonly Mock<IConnectionMultiplexer> _mockMultiplexer;
    private readonly Mock<IDatabase> _mockDatabase;
    private readonly Mock<IServer> _mockServer;
    private readonly Mock<ILogger<RedisCacheService>> _mockLogger;
    private readonly RedisOptions _options;
    private readonly RedisCacheService _service;

    public RedisCacheServiceTests()
    {
        _mockMultiplexer = new Mock<IConnectionMultiplexer>();
        _mockDatabase = new Mock<IDatabase>();
        _mockServer = new Mock<IServer>();
        _mockLogger = new Mock<ILogger<RedisCacheService>>();

        _options = new RedisOptions
        {
            ConnectionString = "localhost:6379,abortConnect=false",
            InstanceName = "NewsHubTest:",
            DefaultExpirationMinutes = 15
        };

        var optionsWrapper = Options.Create(_options);

        _mockMultiplexer.Setup(m => m.IsConnected).Returns(true);
        _mockMultiplexer.Setup(m => m.GetDatabase(It.IsAny<int>(), It.IsAny<object>())).Returns(_mockDatabase.Object);

        var endPoint = new IPEndPoint(IPAddress.Loopback, 6379);
        _mockMultiplexer.Setup(m => m.GetEndPoints(It.IsAny<bool>())).Returns([endPoint]);
        _mockMultiplexer.Setup(m => m.GetServer(It.IsAny<EndPoint>(), It.IsAny<object>())).Returns(_mockServer.Object);

        _mockServer.Setup(s => s.IsConnected).Returns(true);
        _mockServer.Setup(s => s.IsReplica).Returns(false);

        _service = new RedisCacheService(_mockMultiplexer.Object, optionsWrapper, _mockLogger.Object);
    }

    public sealed record TestCacheModel(Guid Id, string Name, int Value);

    [Fact]
    public async Task GetAsync_WhenKeyExists_ReturnsDeserializedObject()
    {
        // Arrange
        var expected = new TestCacheModel(Guid.NewGuid(), "Technology", 42);
        var json = JsonSerializer.Serialize(expected, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
        _mockDatabase
            .Setup(d => d.StringGetAsync("NewsHubTest:categories:tech", It.IsAny<CommandFlags>()))
            .ReturnsAsync(new RedisValue(json));

        // Act
        var result = await _service.GetAsync<TestCacheModel>("categories:tech");

        // Assert
        Assert.NotNull(result);
        Assert.Equal(expected.Id, result.Id);
        Assert.Equal(expected.Name, result.Name);
        Assert.Equal(expected.Value, result.Value);
    }

    [Fact]
    public async Task GetAsync_WhenKeyDoesNotExist_ReturnsNull()
    {
        // Arrange
        _mockDatabase
            .Setup(d => d.StringGetAsync("NewsHubTest:missing", It.IsAny<CommandFlags>()))
            .ReturnsAsync(RedisValue.Null);

        // Act
        var result = await _service.GetAsync<TestCacheModel>("missing");

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task GetAsync_WhenMalformedJsonStored_ReturnsNullAndLogsWarning()
    {
        // Arrange - CodeRabbit Review 2: Treat unreadable cache entry as a miss
        _mockDatabase
            .Setup(d => d.StringGetAsync("NewsHubTest:corrupted", It.IsAny<CommandFlags>()))
            .ReturnsAsync(new RedisValue("{not-valid-json"));

        // Act
        var result = await _service.GetAsync<TestCacheModel>("corrupted");

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task GetAsync_WhenRedisThrowsException_ReturnsNullAndLogsWarning()
    {
        // Arrange
        _mockDatabase
            .Setup(d => d.StringGetAsync(It.IsAny<RedisKey>(), It.IsAny<CommandFlags>()))
            .ThrowsAsync(new RedisConnectionException(ConnectionFailureType.UnableToConnect, "Server down"));

        // Act
        var result = await _service.GetAsync<TestCacheModel>("error:key");

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task GetAsync_WhenRedisNotConnected_ReturnsNullWithoutCallingDatabase()
    {
        // Arrange
        _mockMultiplexer.Setup(m => m.IsConnected).Returns(false);

        // Act
        var result = await _service.GetAsync<TestCacheModel>("notconnected:key");

        // Assert
        Assert.Null(result);
        _mockDatabase.Verify(d => d.StringGetAsync(It.IsAny<RedisKey>(), It.IsAny<CommandFlags>()), Times.Never);
    }

    [Fact]
    public async Task SetAsync_WithValidValue_CallsStringSetAsyncWithTtl()
    {
        // Arrange
        var model = new TestCacheModel(Guid.NewGuid(), "Articles", 100);
        var customTtl = TimeSpan.FromMinutes(60);

        _mockDatabase
            .Setup(d => d.StringSetAsync(
                "NewsHubTest:articles:1",
                It.IsAny<RedisValue>(),
                customTtl,
                It.IsAny<bool>(),
                It.IsAny<When>(),
                It.IsAny<CommandFlags>()))
            .ReturnsAsync(true);

        // Act
        var success = await _service.SetAsync("articles:1", model, customTtl);

        // Assert
        Assert.True(success);
        _mockDatabase.Verify(d => d.StringSetAsync(
            "NewsHubTest:articles:1",
            It.Is<RedisValue>(v => v.ToString().Contains("Articles")),
            customTtl,
            It.IsAny<bool>(),
            It.IsAny<When>(),
            It.IsAny<CommandFlags>()), Times.Once);
    }

    [Fact]
    public async Task SetAsync_WhenRedisThrowsException_LogsWarningWithoutCrashing()
    {
        // Arrange
        var model = new TestCacheModel(Guid.NewGuid(), "Failing", 0);
        _mockDatabase
            .Setup(d => d.StringSetAsync(
                It.IsAny<RedisKey>(),
                It.IsAny<RedisValue>(),
                It.IsAny<TimeSpan?>(),
                It.IsAny<bool>(),
                It.IsAny<When>(),
                It.IsAny<CommandFlags>()))
            .ThrowsAsync(new RedisTimeoutException("Timeout", CommandStatus.WaitingToBeSent));

        // Act & Assert (Should not throw and return false)
        var success = await _service.SetAsync("fail:key", model);
        Assert.False(success);
    }

    [Fact]
    public async Task GetOrCreateAsync_WhenCacheHit_ReturnsCachedItemWithoutCallingFactory()
    {
        // Arrange
        var cached = new TestCacheModel(Guid.NewGuid(), "Cached", 1);
        var json = JsonSerializer.Serialize(cached, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
        _mockDatabase
            .Setup(d => d.StringGetAsync("NewsHubTest:item:1", It.IsAny<CommandFlags>()))
            .ReturnsAsync(new RedisValue(json));

        var factoryCalled = false;

        // Act
        var result = await _service.GetOrCreateAsync("item:1", ct =>
        {
            factoryCalled = true;
            return Task.FromResult(new TestCacheModel(Guid.NewGuid(), "Fresh", 2));
        });

        // Assert
        Assert.False(factoryCalled);
        Assert.Equal("Cached", result.Name);
    }

    [Fact]
    public async Task GetOrCreateAsync_WhenCacheMiss_CallsFactoryAndCachesResult()
    {
        // Arrange
        _mockDatabase
            .Setup(d => d.StringGetAsync("NewsHubTest:item:2", It.IsAny<CommandFlags>()))
            .ReturnsAsync(RedisValue.Null);

        var fresh = new TestCacheModel(Guid.NewGuid(), "Fresh", 99);

        // Act
        var result = await _service.GetOrCreateAsync("item:2", ct => Task.FromResult(fresh), TimeSpan.FromMinutes(10));

        // Assert
        Assert.Equal(fresh.Id, result.Id);
        _mockDatabase.Verify(d => d.StringSetAsync(
            "NewsHubTest:item:2",
            It.IsAny<RedisValue>(),
            TimeSpan.FromMinutes(10),
            It.IsAny<bool>(),
            It.IsAny<When>(),
            It.IsAny<CommandFlags>()), Times.Once);
    }

    [Fact]
    public async Task GetOrCreateAsync_WhenRedisOffline_FallsBackToFactoryDirectly()
    {
        // Arrange
        _mockMultiplexer.Setup(m => m.IsConnected).Returns(false);
        var fresh = new TestCacheModel(Guid.NewGuid(), "OfflineFallback", 100);

        // Act
        var result = await _service.GetOrCreateAsync("offline:key", ct => Task.FromResult(fresh));

        // Assert
        Assert.Equal("OfflineFallback", result.Name);
    }

    [Fact]
    public async Task RemoveAsync_CallsKeyDeleteAsyncWithPrefixedKey()
    {
        // Arrange
        _mockDatabase
            .Setup(d => d.KeyDeleteAsync("NewsHubTest:article:delete", It.IsAny<CommandFlags>()))
            .ReturnsAsync(true);

        // Act
        var success = await _service.RemoveAsync("article:delete");

        // Assert
        Assert.True(success);
        _mockDatabase.Verify(d => d.KeyDeleteAsync("NewsHubTest:article:delete", It.IsAny<CommandFlags>()), Times.Once);
    }

    [Fact]
    public async Task RemoveAsync_WhenRedisOffline_ReturnsFalse()
    {
        // Arrange - CodeRabbit Review 4: Return false when invalidation cannot reach Redis
        _mockMultiplexer.Setup(m => m.IsConnected).Returns(false);

        // Act
        var success = await _service.RemoveAsync("offline:key");

        // Assert
        Assert.False(success);
    }

    [Fact]
    public async Task RemoveByPrefixAsync_EscapesGlobCharactersAndDeletesInPipeline()
    {
        // Arrange - CodeRabbit Review 5 & 6: Glob escaping and CROSSSLOT-safe pipelining
        var keys = new RedisKey[] { "NewsHubTest:articles:1", "NewsHubTest:articles:2" };
        _mockServer
            .Setup(s => s.KeysAsync(
                It.IsAny<int>(),
                (RedisValue)"NewsHubTest:art\\*icles:\\?*",
                It.IsAny<int>(),
                It.IsAny<long>(),
                It.IsAny<int>(),
                It.IsAny<CommandFlags>()))
            .Returns(ToAsyncEnumerable(keys));

        _mockDatabase
            .Setup(d => d.KeyDeleteAsync(It.IsAny<RedisKey>(), It.IsAny<CommandFlags>()))
            .ReturnsAsync(true);

        // Act - with glob characters in prefix
        var success = await _service.RemoveByPrefixAsync("art*icles:?");

        // Assert
        Assert.True(success);
        _mockDatabase.Verify(d => d.KeyDeleteAsync("NewsHubTest:articles:1", It.IsAny<CommandFlags>()), Times.Once);
        _mockDatabase.Verify(d => d.KeyDeleteAsync("NewsHubTest:articles:2", It.IsAny<CommandFlags>()), Times.Once);
    }

    [Fact]
    public async Task ExistsAsync_WhenKeyExists_ReturnsTrue()
    {
        // Arrange
        _mockDatabase
            .Setup(d => d.KeyExistsAsync("NewsHubTest:exists", It.IsAny<CommandFlags>()))
            .ReturnsAsync(true);

        // Act
        var exists = await _service.ExistsAsync("exists");

        // Assert
        Assert.True(exists);
    }

    [Fact]
    public async Task AcquireLockAsync_WhenLockAvailable_ReturnsDisposableHandle()
    {
        // Arrange
        _mockDatabase
            .Setup(d => d.LockTakeAsync(
                "NewsHubTest:lock:article:slug",
                It.IsAny<RedisValue>(),
                TimeSpan.FromSeconds(5),
                It.IsAny<CommandFlags>()))
            .ReturnsAsync(true);

        _mockDatabase
            .Setup(d => d.LockRelease(
                "NewsHubTest:lock:article:slug",
                It.IsAny<RedisValue>(),
                It.IsAny<CommandFlags>()))
            .Returns(true);

        // Act
        var handle = await _service.AcquireLockAsync("article:slug", TimeSpan.FromSeconds(5));

        // Assert
        Assert.NotNull(handle);

        // Dispose should call LockRelease
        handle.Dispose();
        _mockDatabase.Verify(d => d.LockRelease(
            "NewsHubTest:lock:article:slug",
            It.IsAny<RedisValue>(),
            It.IsAny<CommandFlags>()), Times.Once);
    }

    [Fact]
    public async Task AcquireLockAsync_WhenLockBusyAndNoTimeout_ReturnsNull()
    {
        // Arrange
        _mockDatabase
            .Setup(d => d.LockTakeAsync(
                It.IsAny<RedisKey>(),
                It.IsAny<RedisValue>(),
                It.IsAny<TimeSpan>(),
                It.IsAny<CommandFlags>()))
            .ReturnsAsync(false);

        // Act
        var handle = await _service.AcquireLockAsync("busy:key", TimeSpan.FromSeconds(5));

        // Assert
        Assert.Null(handle);
    }

    [Fact]
    public async Task AcquireLockAsync_WhenRedisOffline_ReturnsNullSafely()
    {
        // Arrange
        _mockMultiplexer.Setup(m => m.IsConnected).Returns(false);

        // Act
        var handle = await _service.AcquireLockAsync("offline:lock", TimeSpan.FromSeconds(5));

        // Assert
        Assert.Null(handle);
    }

    [Fact]
    public async Task SetIfNotExistsAsync_WhenKeyDoesNotExist_ReturnsTrueAndUsesWhenNotExists()
    {
        // Arrange
        _mockDatabase
            .Setup(d => d.StringSetAsync(
                "NewsHubTest:article:1:viewed:u:abc",
                "1",
                TimeSpan.FromMinutes(30),
                false,
                When.NotExists,
                CommandFlags.None))
            .ReturnsAsync(true);

        // Act
        var created = await _service.SetIfNotExistsAsync("article:1:viewed:u:abc", "1", TimeSpan.FromMinutes(30));

        // Assert
        Assert.True(created);
    }

    [Fact]
    public async Task SetIfNotExistsAsync_WhenRedisOffline_ReturnsFalseSafely()
    {
        // Arrange
        _mockMultiplexer.Setup(m => m.IsConnected).Returns(false);

        // Act
        var created = await _service.SetIfNotExistsAsync("article:1:viewed:u:abc", "1", TimeSpan.FromMinutes(30));

        // Assert
        Assert.False(created);
    }

    private static async IAsyncEnumerable<T> ToAsyncEnumerable<T>(IEnumerable<T> items)
    {
        foreach (var item in items)
        {
            await Task.Yield();
            yield return item;
        }
    }
}
