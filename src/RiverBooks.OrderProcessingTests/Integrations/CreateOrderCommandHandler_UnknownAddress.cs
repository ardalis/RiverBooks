using Ardalis.Result;
using NSubstitute;
using RiverBooks.OrderProcessing.Contracts;
using RiverBooks.OrderProcessing.Domain;
using RiverBooks.OrderProcessing.Integrations;
using RiverBooks.OrderProcessing.Interfaces;
using Shouldly;
using Xunit;

namespace RiverBooks.OrderProcessingTests.Integrations;

public class CreateOrderCommandHandler_UnknownAddress
{
  [Fact]
  public async Task ReturnsNotFoundNamingTheShippingAddress_WhenShippingAddressIsUnknownAsync()
  {
    // Arrange
    var cache = TestData.CacheWith(shipping: Result.NotFound(), billing: Result.Success(TestData.Billing));
    var handler = new CreateOrderCommandHandler(Substitute.For<IOrderRepository>(), cache);

    // Act
    var result = await handler.Handle(TestData.Command(), CancellationToken.None);

    // Assert
    result.Status.ShouldBe(ResultStatus.NotFound);
    result.Errors.ShouldHaveSingleItem().ShouldBe($"Shipping address {TestData.ShippingId} was not found.");
  }

  [Fact]
  public async Task ReturnsNotFoundNamingTheBillingAddress_WhenBillingAddressIsUnknownAsync()
  {
    // Arrange
    var cache = TestData.CacheWith(shipping: Result.Success(TestData.Shipping), billing: Result.NotFound());
    var handler = new CreateOrderCommandHandler(Substitute.For<IOrderRepository>(), cache);

    // Act
    var result = await handler.Handle(TestData.Command(), CancellationToken.None);

    // Assert
    result.Status.ShouldBe(ResultStatus.NotFound);
    result.Errors.ShouldHaveSingleItem().ShouldBe($"Billing address {TestData.BillingId} was not found.");
  }

  [Fact]
  public async Task DoesNotAddOrSaveAnOrder_WhenShippingAddressIsUnknownAsync()
  {
    // Arrange
    var repository = Substitute.For<IOrderRepository>();
    var cache = TestData.CacheWith(shipping: Result.NotFound(), billing: Result.Success(TestData.Billing));
    var handler = new CreateOrderCommandHandler(repository, cache);

    // Act
    await handler.Handle(TestData.Command(), CancellationToken.None);

    // Assert
    await repository.DidNotReceive().AddAsync(Arg.Any<Order>());
    await repository.DidNotReceive().SaveChangesAsync();
  }

  [Fact]
  public async Task DoesNotAddOrSaveAnOrder_WhenBillingAddressIsUnknownAsync()
  {
    // Arrange
    var repository = Substitute.For<IOrderRepository>();
    var cache = TestData.CacheWith(shipping: Result.Success(TestData.Shipping), billing: Result.NotFound());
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
