using System.Text.Json;
using Ardalis.Result;
using Microsoft.Extensions.Logging;
using RiverBooks.OrderProcessing.Domain;
using RiverBooks.OrderProcessing.Interfaces;
using StackExchange.Redis;

namespace RiverBooks.OrderProcessing.Infrastructure;

internal class RedisOrderAddressCache : IOrderAddressCache
{
  /// <summary>
  /// Every key this cache writes starts with this prefix, so <see cref="FlushAsync"/> can find
  /// and delete exactly this cache's entries without touching anything else in Redis.
  /// </summary>
  internal const string KeyPrefix = "OrderProcessing:OrderAddress:";

  private const int FlushPageSize = 250;

  private readonly IConnectionMultiplexer _connectionMultiplexer;
  private readonly IDatabase _db;
  private readonly ILogger<RedisOrderAddressCache> _logger;

  public RedisOrderAddressCache(ILogger<RedisOrderAddressCache> logger, IConnectionMultiplexer connectionMultiplexer)
  {
    _connectionMultiplexer = connectionMultiplexer;
    _db = connectionMultiplexer.GetDatabase();
    _logger = logger;
  }

  internal static RedisKey KeyFor(Guid addressId) => KeyPrefix + addressId.ToString();

  public async Task<Result<OrderAddress>> GetByIdAsync(Guid id)
  {
    string? fetchedJson = await _db.StringGetAsync(KeyFor(id));

    if (fetchedJson is null)
    {
      _logger.LogWarning("Address {id} not found in {db}", id, "REDIS");
      return Result.NotFound();
    }
    var address = JsonSerializer.Deserialize<OrderAddress>(fetchedJson);

    if (address is null) return Result.NotFound();

    _logger.LogInformation("Address {id} returned from {db}", id, "REDIS");
    return Result.Success(address);
  }

  public async Task<Result> StoreAsync(OrderAddress orderAddress)
  {
    var addressJson = JsonSerializer.Serialize(orderAddress);

    await _db.StringSetAsync(KeyFor(orderAddress.Id), addressJson);
    _logger.LogInformation("Address {id} stored in {db}", orderAddress.Id, "REDIS");

    return Result.Success();
  }

  /// <summary>
  /// Deletes only this cache's keys. Keys are found with SCAN (not KEYS, and not FLUSHDB), so
  /// this works on a connection without admin mode and doesn't block Redis. Each primary is
  /// scanned, and keys are deleted one per command (pipelined) so it also works on a cluster,
  /// where one multi-key DEL can't span hash slots.
  /// </summary>
  /// <exception cref="InvalidOperationException">No connected primary server was available.</exception>
  public async Task FlushAsync()
  {
    long deleted = 0;
    var scannedAnyPrimary = false;
    var pattern = new RedisValue(KeyPrefix + "*");

    foreach (var endpoint in _connectionMultiplexer.GetEndPoints())
    {
      var server = _connectionMultiplexer.GetServer(endpoint);
      if (!server.IsConnected || server.IsReplica) continue;
      scannedAnyPrimary = true;

      var batch = new List<RedisKey>(FlushPageSize);
      await foreach (var key in server.KeysAsync(_db.Database, pattern, FlushPageSize))
      {
        batch.Add(key);
        if (batch.Count == FlushPageSize)
        {
          deleted += await DeleteAsync(batch);
          batch.Clear();
        }
      }

      deleted += await DeleteAsync(batch);
    }

    if (!scannedAnyPrimary)
    {
      throw new InvalidOperationException(
        "Could not flush the order address cache: no connected Redis primary.");
    }

    _logger.LogWarning("Flushed {count} cached addresses from {db}", deleted, "REDIS");
  }

  private async Task<long> DeleteAsync(List<RedisKey> keys)
  {
    var results = await Task.WhenAll(keys.Select(key => _db.KeyDeleteAsync(key)));
    return results.Count(wasDeleted => wasDeleted);
  }
}
