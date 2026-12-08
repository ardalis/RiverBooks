using RiverBooks.OrderProcessing.Domain;
using RiverBooks.OrderProcessing.Infrastructure.Data;
using Shouldly;
using Xunit;

namespace RiverBooks.OrderProcessingTests.Data;

// OrderItem has no parameterless constructor, so EF Core materializes it through its public
// constructor (guard clauses included). These tests prove the round trip still works against
// a real database, with the domain-only DomainEvents property ignored by the model.
public class OrderPersistence(OrderProcessingDatabase database) : IClassFixture<OrderProcessingDatabase>
{
  [Fact]
  public async Task LoadsOrderWithItemsAsync()
  {
    var shipping = new Address("123 Main St", "Apt 4", "Kent", "OH", "44240", "USA");
    var billing = new Address("1 Billing Way", "", "Hudson", "OH", "44236", "USA");
    var orderItem = new OrderItem(Guid.NewGuid(), 2, 9.99m, "The Two Towers by J.R.R. Tolkien");
    var order = Order.Factory.Create(Guid.NewGuid(), shipping, billing, [orderItem]);

    await using (var saveContext = database.CreateDbContext())
    {
      saveContext.Orders.Add(order);
      await saveContext.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    // Load through the same repository and specification the app's order details query uses.
    await using var dbContext = database.CreateDbContext();
    var repository = new EfOrderRepository(dbContext);
    var loaded = await repository.FirstOrDefaultAsync(new OrderByIdForUserSpec(order.Id, order.UserId));

    loaded.ShouldNotBeNull();
    loaded.DateCreated.ShouldBe(order.DateCreated);
    loaded.UserId.ShouldBe(order.UserId);
    loaded.ShippingAddress.ShouldBe(shipping);
    loaded.BillingAddress.ShouldBe(billing);
    loaded.DomainEvents.ShouldBeEmpty();

    var loadedItem = loaded.OrderItems.ShouldHaveSingleItem();
    loadedItem.Id.ShouldBe(orderItem.Id);
    loadedItem.BookId.ShouldBe(orderItem.BookId);
    loadedItem.Quantity.ShouldBe(2);
    loadedItem.UnitPrice.ShouldBe(9.99m);
    loadedItem.Description.ShouldBe("The Two Towers by J.R.R. Tolkien");
  }
}
