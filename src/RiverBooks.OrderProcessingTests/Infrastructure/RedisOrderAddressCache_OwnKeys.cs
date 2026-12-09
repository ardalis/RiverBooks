using Mediator;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using RiverBooks.OrderProcessing.Domain;
using RiverBooks.OrderProcessing.Infrastructure;
using Shouldly;
using StackExchange.Redis;
using Xunit;

namespace RiverBooks.OrderProcessingTests.Infrastructure;

// Runs against a real Redis without admin mode (see RedisContainerFixture). The tests share one
// container and FlushAsync deletes every cached address, including other tests' entries, so
// these tests rely on xUnit running the tests in one class serially. Don't parallelize them.
public class RedisOrderAddressCache_OwnKeys(RedisContainerFixture redis) : IClassFixture<RedisContainerFixture>
{
  [Fact]
  public async Task StoresUnderPrefixedKey_WhenAddressIsStoredAsync()
  {
    // Arrange
    var cache = CreateCache();
    var orderAddress = MakeAddress();

    // Act
    await cache.StoreAsync(orderAddress);
    var result = await cache.GetByIdAsync(orderAddress.Id);

    // Assert
    result.IsSuccess.ShouldBeTrue();
    result.Value.ShouldBe(orderAddress);
    (await KeyExistsAsync(RedisOrderAddressCache.KeyPrefix + orderAddress.Id)).ShouldBeTrue();
    (await KeyExistsAsync(orderAddress.Id.ToString())).ShouldBeFalse();
  }

  [Fact]
  public async Task RemovesOnlyPrefixedKeys_WhenFlushedAsync()
  {
    // Arrange: more addresses than one SCAN page / delete batch (250)
    var cache = CreateCache();
    var addresses = Enumerable.Range(0, 600).Select(_ => MakeAddress()).ToList();
    foreach (var address in addresses)
    {
      await cache.StoreAsync(address);
    }
    (await CountCachedAsync(addresses)).ShouldBe(addresses.Count);

    var db = redis.Connection.GetDatabase();
    var unrelatedKey = $"SomeOtherModule:{Guid.NewGuid()}";
    var bareGuidKey = Guid.NewGuid().ToString();
    var lookalikeKey = $"OrderProcessing:OrderAddressX:{Guid.NewGuid()}";
    await db.StringSetAsync(unrelatedKey, "keep");
    await db.StringSetAsync(bareGuidKey, "keep");
    await db.StringSetAsync(lookalikeKey, "keep");

    // Act
    await cache.FlushAsync();

    // Assert
    (await CountCachedAsync(addresses)).ShouldBe(0);
    (await db.StringGetAsync(unrelatedKey)).ToString().ShouldBe("keep");
    (await db.StringGetAsync(bareGuidKey)).ToString().ShouldBe("keep");
    (await db.StringGetAsync(lookalikeKey)).ToString().ShouldBe("keep");
  }

  [Fact]
  public async Task RemovesCachedAddress_WhenFlushedThroughReadThroughCacheAsync()
  {
    // Arrange: ReadThroughOrderAddressCache is what the app registers as IOrderAddressCache
    var cache = new ReadThroughOrderAddressCache(CreateCache(),
      Substitute.For<IMediator>(),
      NullLogger<ReadThroughOrderAddressCache>.Instance);
    var orderAddress = MakeAddress();
    await cache.StoreAsync(orderAddress);
    var key = RedisOrderAddressCache.KeyPrefix + orderAddress.Id;
    (await KeyExistsAsync(key)).ShouldBeTrue();

    // Act
    await cache.FlushAsync();

    // Assert
    (await KeyExistsAsync(key)).ShouldBeFalse();
  }

  [Fact]
  public async Task Throws_WhenNoRedisServerIsConnectedAsync()
  {
    // Arrange: abortConnect=false (as in the app's config) gives a multiplexer with no connection
    await using var disconnected = await ConnectionMultiplexer.ConnectAsync(
      "127.0.0.1:1,abortConnect=false,connectTimeout=200,connectRetry=0");
    var cache = new RedisOrderAddressCache(NullLogger<RedisOrderAddressCache>.Instance, disconnected);

    // Act + Assert
    await Should.ThrowAsync<InvalidOperationException>(cache.FlushAsync);
  }

  private RedisOrderAddressCache CreateCache() =>
    new(NullLogger<RedisOrderAddressCache>.Instance, redis.Connection);

  private Task<bool> KeyExistsAsync(string key) => redis.Connection.GetDatabase().KeyExistsAsync(key);

  private async Task<int> CountCachedAsync(IEnumerable<OrderAddress> addresses)
  {
    var exists = await Task.WhenAll(addresses.Select(a => KeyExistsAsync(RedisOrderAddressCache.KeyPrefix + a.Id)));
    return exists.Count(e => e);
  }

  private static OrderAddress MakeAddress() =>
    new(Guid.NewGuid(), new Address("1 Main St", "", "Kent", "OH", "44240", "USA"));
}
