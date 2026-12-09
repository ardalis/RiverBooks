using RiverBooks.OrderProcessing.Domain;
using Shouldly;
using Xunit;

namespace RiverBooks.OrderProcessingTests.Domain;

public class OrderFactory_Create
{
  [Fact]
  public void ThrowsArgumentException_WhenItemListIsEmpty()
  {
    // Arrange
    var noItems = new List<OrderItem>();

    // Act
    var act = () => Order.Factory.Create(Guid.NewGuid(), TestAddresses.Shipping, TestAddresses.Billing, noItems);

    // Assert
    var exception = Should.Throw<ArgumentException>(act);
    exception.ParamName.ShouldBe("orderItems");
  }

  [Fact]
  public void CopiesUserAndBothAddresses_WhenItemsArePresent()
  {
    // Arrange
    var userId = Guid.NewGuid();

    // Act
    var order = Order.Factory.Create(userId, TestAddresses.Shipping, TestAddresses.Billing, [TestItems.One()]);

    // Assert
    order.UserId.ShouldBe(userId);
    order.ShippingAddress.ShouldBe(TestAddresses.Shipping);
    order.BillingAddress.ShouldBe(TestAddresses.Billing);
  }

  [Fact]
  public void CopiesEveryItem_WhenItemsArePresent()
  {
    // Arrange
    var first = TestItems.One();
    var second = TestItems.One();

    // Act
    var order = Order.Factory.Create(Guid.NewGuid(), TestAddresses.Shipping, TestAddresses.Billing, [first, second]);

    // Assert
    order.OrderItems.ShouldBe([first, second]);
  }

  [Fact]
  public void RaisesOneOrderCreatedEventForTheNewOrder_WhenItemsArePresent()
  {
    // Act
    var order = Order.Factory.Create(Guid.NewGuid(), TestAddresses.Shipping, TestAddresses.Billing, [TestItems.One()]);

    // Assert
    var domainEvent = order.DomainEvents.ShouldHaveSingleItem().ShouldBeOfType<OrderCreatedEvent>();
    domainEvent.Order.ShouldBeSameAs(order);
  }
}

file static class TestAddresses
{
  public static readonly Address Shipping =
    new("1 Ship St", "", "Shipton", "OH", "11111", "USA");

  public static readonly Address Billing =
    new("2 Bill Ave", "Suite 9", "Billings", "MT", "22222", "USA");
}

file static class TestItems
{
  public static OrderItem One() => new(Guid.NewGuid(), 1, 9.99m, "A book");
}
