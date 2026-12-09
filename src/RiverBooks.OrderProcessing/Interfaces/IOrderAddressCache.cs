using Ardalis.Result;
using RiverBooks.OrderProcessing.Domain;

namespace RiverBooks.OrderProcessing.Interfaces;

internal interface IOrderAddressCache
{
  Task<Result<OrderAddress>> GetByIdAsync(Guid id);
  Task<Result> StoreAsync(OrderAddress orderAddress);

  /// <summary>
  /// Removes every cached address, and nothing else in the underlying store.
  /// Intended for development and testing only.
  /// </summary>
  Task FlushAsync();
}
