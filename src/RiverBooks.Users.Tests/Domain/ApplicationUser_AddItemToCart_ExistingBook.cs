using RiverBooks.Users.Domain;

namespace RiverBooks.Users.Tests.Domain;

// Adding a book that is already in the cart must merge into the existing line item rather than
// add a second one, and the line must take the latest price and description.
public class ApplicationUser_AddItemToCart_ExistingBook
{
  [Fact]
  public void KeepsSingleLineItem_WhenBookIsAlreadyInCart()
  {
    // Arrange
    var bookId = Guid.NewGuid();
    var user = UserWithBookInCart(bookId);

    // Act
    user.AddItemToCart(new CartItem(bookId, 2, 12.50m, "Updated Title"));

    // Assert
    user.CartItems.ShouldHaveSingleItem();
  }

  [Fact]
  public void SumsQuantities_WhenBookIsAlreadyInCart()
  {
    // Arrange
    var bookId = Guid.NewGuid();
    var user = UserWithBookInCart(bookId, quantity: 3);

    // Act
    user.AddItemToCart(new CartItem(bookId, 2, 12.50m, "Updated Title"));

    // Assert
    user.CartItems.Single().Quantity.ShouldBe(5);
  }

  [Fact]
  public void RefreshesUnitPrice_WhenBookIsAlreadyInCart()
  {
    // Arrange
    var bookId = Guid.NewGuid();
    var user = UserWithBookInCart(bookId, unitPrice: 10.00m);

    // Act
    user.AddItemToCart(new CartItem(bookId, 1, 12.50m, "Updated Title"));

    // Assert
    user.CartItems.Single().UnitPrice.ShouldBe(12.50m);
  }

  [Fact]
  public void RefreshesDescription_WhenBookIsAlreadyInCart()
  {
    // Arrange
    var bookId = Guid.NewGuid();
    var user = UserWithBookInCart(bookId, description: "Original Title");

    // Act
    user.AddItemToCart(new CartItem(bookId, 1, 12.50m, "Updated Title"));

    // Assert
    user.CartItems.Single().Description.ShouldBe("Updated Title");
  }

  private static ApplicationUser UserWithBookInCart(Guid bookId,
    int quantity = 1,
    decimal unitPrice = 10.00m,
    string description = "Original Title")
  {
    var user = new ApplicationUser();
    user.AddItemToCart(new CartItem(bookId, quantity, unitPrice, description));

    return user;
  }
}
