using Ardalis.Result;
using NSubstitute;
using RiverBooks.OrderProcessing.Contracts;
using RiverBooks.OrderProcessing.Domain;
using RiverBooks.OrderProcessing.Integrations;
using RiverBooks.OrderProcessing.Interfaces;
using Shouldly;
using Xunit;

namespace RiverBooks.OrderProcessingTests.Integrations;

public class CreateOrderCommandHandler_KnownAddresses
{
  [Fact]
  public async Task ReturnsIdOfTheSavedOrder_WhenBothAddressesAreFoundAsync()
  {
    // Arrange
    var repository = Substitute.For<IOrderRepository>();
    Order? added = null;
    await repository.AddAsync(Arg.Do<Order>(o => added = o));
    var handler = new CreateOrderCommandHandler(repository, TestData.CacheWithBothAddresses());

    // Act
    var result = await handler.Handle(TestData.Command(), CancellationToken.None);

    // Assert
    result.IsSuccess.ShouldBeTrue();
    added.ShouldNotBeNull();
    result.Value.OrderId.ShouldBe(added.Id);
    Received.InOrder(() =>
    {
      repository.AddAsync(added);
      repository.SaveChangesAsync();
    });
  }

  [Fact]
  public async Task StoresShippingAndBillingAddressesInTheirOwnFields_WhenBothAddressesAreFoundAsync()
  {
    // Arrange
    var repository = Substitute.For<IOrderRepository>();
    Order? added = null;
    await repository.AddAsync(Arg.Do<Order>(o => added = o));
    var handler = new CreateOrderCommandHandler(repository, TestData.CacheWithBothAddresses());

    // Act
    await handler.Handle(TestData.Command(), CancellationToken.None);

    // Assert
    added.ShouldNotBeNull();
    added.ShippingAddress.ShouldBe(TestData.Shipping.Address);
    added.BillingAddress.ShouldBe(TestData.Billing.Address);
  }

  [Fact]
  public async Task CopiesUserAndItemsFromTheCommand_WhenBothAddressesAreFoundAsync()
  {
    // Arrange
    var repository = Substitute.For<IOrderRepository>();
    Order? added = null;
    await repository.AddAsync(Arg.Do<Order>(o => added = o));
    var handler = new CreateOrderCommandHandler(repository, TestData.CacheWithBothAddresses());
    var command = TestData.Command();

    // Act
    await handler.Handle(command, CancellationToken.None);

    // Assert
    added.ShouldNotBeNull();
    added.UserId.ShouldBe(command.UserId);
    var item = added.OrderItems.ShouldHaveSingleItem();
    var expected = command.OrderItems.Single();
    item.BookId.ShouldBe(expected.BookId);
    item.Quantity.ShouldBe(expected.Quantity);
    item.UnitPrice.ShouldBe(expected.UnitPrice);
    item.Description.ShouldBe(expected.Description);
  }
}

file static class TestData
{
  public static readonly OrderAddress Shipping =
    new(Guid.NewGuid(), new Address("1 Ship St", "", "Shipton", "OH", "11111", "USA"));

  public static readonly OrderAddress Billing =
    new(Guid.NewGuid(), new Address("2 Bill Ave", "Suite 9", "Billings", "MT", "22222", "USA"));

  public static CreateOrderCommand Command() =>
    new(Guid.NewGuid(),
        Shipping.Id,
        Billing.Id,
        [new OrderItemDetails(Guid.NewGuid(), 2, 12.50m, "A book")]);

  public static IOrderAddressCache CacheWithBothAddresses()
  {
    var cache = Substitute.For<IOrderAddressCache>();
    cache.GetByIdAsync(Shipping.Id).Returns(Result.Success(Shipping));
    cache.GetByIdAsync(Billing.Id).Returns(Result.Success(Billing));
    return cache;
  }
}
