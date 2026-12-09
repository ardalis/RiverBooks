using StackExchange.Redis;
using Testcontainers.Redis;
using Xunit;

namespace RiverBooks.OrderProcessingTests.Infrastructure;

// A throwaway Redis container. The connection deliberately does NOT set allowAdmin, matching
// the app's configuration, so a cache that needs admin commands (such as FLUSHDB) fails here.
public class RedisContainerFixture : IAsyncLifetime
{
  private const string RedisImage = "redis:7.4.2-alpine";

  private readonly RedisContainer _container = new RedisBuilder(RedisImage).Build();

  public IConnectionMultiplexer Connection { get; private set; } = null!;

  public async ValueTask InitializeAsync()
  {
    await _container.StartAsync();
    Connection = await ConnectionMultiplexer.ConnectAsync(_container.GetConnectionString());
  }

  public async ValueTask DisposeAsync()
  {
    if (Connection is not null)
    {
      await Connection.DisposeAsync();
    }
    await _container.DisposeAsync();
  }
}
