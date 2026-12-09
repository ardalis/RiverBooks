using RiverBooks.Users.Domain;

namespace RiverBooks.Users.Tests.Domain;

public class ApplicationUser_AddItemToCart_NewBook
{
  [Fact]
  public void AddsItemAsSeparateLine_WhenCartHoldsADifferentBook()
  {
    // Arrange
    var user = new ApplicationUser();
    var existing = new CartItem(Guid.NewGuid(), 1, 5.00m, "Existing Book");
    user.AddItemToCart(existing);
    var newItem = new CartItem(Guid.NewGuid(), 2, 9.99m, "New Book");

    // Act
    user.AddItemToCart(newItem);

    // Assert
    user.CartItems.Count.ShouldBe(2);
    user.CartItems.ShouldContain(newItem);
    existing.Quantity.ShouldBe(1);
  }
}
