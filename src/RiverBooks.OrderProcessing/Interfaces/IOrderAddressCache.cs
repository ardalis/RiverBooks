using Ardalis.Result;
using RiverBooks.OrderProcessing.Domain;

namespace RiverBooks.OrderProcessing.Interfaces;

internal interface IOrderAddressCache
{
  Task<Result<OrderAddress>> GetByIdAsync(Guid id);
  Task<Result> StoreAsync(OrderAddress orderAddress);

  /// <summary>
  /// Flushes the entire cache store (for Redis, the whole database, not just address keys).
  /// Intended for development and testing only.
  /// </summary>
  Task FlushAsync();
}
