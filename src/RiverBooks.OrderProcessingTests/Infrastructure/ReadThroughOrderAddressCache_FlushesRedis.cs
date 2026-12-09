using Mediator;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using RiverBooks.OrderProcessing.Infrastructure;
using StackExchange.Redis;
using Xunit;

namespace RiverBooks.OrderProcessingTests.Infrastructure;

public class ReadThroughOrderAddressCache_FlushesRedis
{
  [Fact]
  public async Task FlushesTheRedisDatabase_WhenFlushAsyncIsCalledAsync()
  {
    // Arrange
    var database = Substitute.For<IDatabase>();
    var connection = Substitute.For<IConnectionMultiplexer>();
    connection.GetDatabase(Arg.Any<int>(), Arg.Any<object?>()).Returns(database);

    var redisCache = new RedisOrderAddressCache(NullLogger<RedisOrderAddressCache>.Instance, connection);
    var cache = new ReadThroughOrderAddressCache(redisCache,
      Substitute.For<IMediator>(),
      NullLogger<ReadThroughOrderAddressCache>.Instance);

    // Act
    await cache.FlushAsync();

    // Assert
    await database.Received(1).ExecuteAsync("FLUSHDB", Arg.Any<object[]>());
  }
}
