using Ardalis.Result;
using NSubstitute;
using RiverBooks.OrderProcessing.Contracts;
using RiverBooks.OrderProcessing.Domain;
using RiverBooks.OrderProcessing.Integrations;
using RiverBooks.OrderProcessing.Interfaces;
using Shouldly;
using Xunit;

namespace RiverBooks.OrderProcessingTests.Integrations;

public class CreateOrderCommandHandler_AddressLookupError
{
  [Theory]
  [InlineData(true)]
  [InlineData(false)]
  public async Task PassesTheErrorThroughUnchanged_WhenAnAddressLookupErrorsAsync(bool shippingFails)
  {
    // Arrange
    Result<OrderAddress> failure = Result.Error("cache unavailable");
    var cache = shippingFails
      ? TestData.CacheWith(shipping: failure, billing: Result.Success(TestData.Billing))
      : TestData.CacheWith(shipping: Result.Success(TestData.Shipping), billing: failure);
    var handler = new CreateOrderCommandHandler(Substitute.For<IOrderRepository>(), cache);

    // Act
    var result = await handler.Handle(TestData.Command(), CancellationToken.None);

    // Assert
    result.Status.ShouldBe(ResultStatus.Error);
    result.Errors.ShouldHaveSingleItem().ShouldBe("cache unavailable");
  }

  [Theory]
  [InlineData(true)]
  [InlineData(false)]
  public async Task DoesNotAddOrSaveAnOrder_WhenAnAddressLookupErrorsAsync(bool shippingFails)
  {
    // Arrange
    var repository = Substitute.For<IOrderRepository>();
    Result<OrderAddress> failure = Result.Error("cache unavailable");
    var cache = shippingFails
      ? TestData.CacheWith(shipping: failure, billing: Result.Success(TestData.Billing))
      : TestData.CacheWith(shipping: Result.Success(TestData.Shipping), billing: failure);
    var handler = new CreateOrderCommandHandler(repository, cache);

    // Act
    await handler.Handle(TestData.Command(), CancellationToken.None);

    // Assert
    await repository.DidNotReceive().AddAsync(Arg.Any<Order>());
    await repository.DidNotReceive().SaveChangesAsync();
  }
}

file static class TestData
{
  public static readonly Guid ShippingId = Guid.NewGuid();
  public static readonly Guid BillingId = Guid.NewGuid();

  public static readonly OrderAddress Shipping =
    new(ShippingId, new Address("1 Ship St", "", "Shipton", "OH", "11111", "USA"));

  public static readonly OrderAddress Billing =
    new(BillingId, new Address("2 Bill Ave", "Suite 9", "Billings", "MT", "22222", "USA"));

  public static CreateOrderCommand Command() =>
    new(Guid.NewGuid(),
        ShippingId,
        BillingId,
        [new OrderItemDetails(Guid.NewGuid(), 1, 9.99m, "A book")]);

  public static IOrderAddressCache CacheWith(Result<OrderAddress> shipping, Result<OrderAddress> billing)
  {
    var cache = Substitute.For<IOrderAddressCache>();
    cache.GetByIdAsync(ShippingId).Returns(shipping);
    cache.GetByIdAsync(BillingId).Returns(billing);
    return cache;
  }
}
