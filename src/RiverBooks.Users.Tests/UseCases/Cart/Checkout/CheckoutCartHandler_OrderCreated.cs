using Ardalis.Result;
using Mediator;
using NSubstitute;
using RiverBooks.EmailSending.Contracts;
using RiverBooks.OrderProcessing.Contracts;
using RiverBooks.Users.Domain;
using RiverBooks.Users.Interfaces;
using RiverBooks.Users.UseCases.Cart.AddItem;
using RiverBooks.Users.UseCases.Cart.Checkout;

namespace RiverBooks.Users.Tests.UseCases.Cart.Checkout;

public class CheckoutCartHandler_OrderCreated
{
  private const string EmailAddress = "reader@example.com";

  [Fact]
  public async Task ReturnsNewOrderId_WhenOrderIsCreatedAsync()
  {
    // Arrange
    var orderId = Guid.NewGuid();
    var (handler, _, _) = CheckoutFixture.Make(UserWithOneCartItem(), orderId);

    // Act
    var result = await handler.Handle(CheckoutFixture.Command(EmailAddress), CancellationToken.None);

    // Assert
    result.Status.ShouldBe(ResultStatus.Ok);
    result.Value.ShouldBe(orderId);
  }

  [Fact]
  public async Task SendsCartItemsAndAddressesToOrderProcessing_WhenCheckingOutAsync()
  {
    // Arrange
    var user = new ApplicationUser { Email = EmailAddress };
    var bookId = Guid.NewGuid();
    user.AddItemToCart(new CartItem(bookId, 2, 9.99m, "The Hobbit by J.R.R. Tolkien"));
    var (handler, _, mediator) = CheckoutFixture.Make(user, Guid.NewGuid());
    var command = CheckoutFixture.Command(EmailAddress);

    // Act
    await handler.Handle(command, CancellationToken.None);

    // Assert
    await mediator.Received(1).Send(
      Arg.Is<CreateOrderCommand>(c =>
        c.UserId == Guid.Parse(user.Id) &&
        c.ShippingAddressId == command.shippingAddressId &&
        c.BillingAddressId == command.billingAddressId &&
        c.OrderItems.Count == 1 &&
        c.OrderItems[0] == new OrderItemDetails(bookId, 2, 9.99m, "The Hobbit by J.R.R. Tolkien")),
      Arg.Any<CancellationToken>());
  }

  [Fact]
  public async Task SavesEmptiedCart_WhenOrderIsCreatedAsync()
  {
    // Arrange
    var user = UserWithOneCartItem();
    var (handler, repository, _) = CheckoutFixture.Make(user, Guid.NewGuid());
    int? cartItemsWhenSaved = null;
    repository.When(r => r.SaveChangesAsync()).Do(_ => cartItemsWhenSaved = user.CartItems.Count);

    // Act
    await handler.Handle(CheckoutFixture.Command(EmailAddress), CancellationToken.None);

    // Assert
    // Checked at save time: clearing the cart after saving would leave it full in the database.
    cartItemsWhenSaved.ShouldBe(0);
    await repository.Received(1).SaveChangesAsync();
  }

  [Fact]
  public async Task QueuesConfirmationEmailToUser_WhenOrderIsCreatedAsync()
  {
    // Arrange
    var (handler, _, mediator) = CheckoutFixture.Make(UserWithOneCartItem(), Guid.NewGuid());

    // Act
    await handler.Handle(CheckoutFixture.Command(EmailAddress), CancellationToken.None);

    // Assert
    await mediator.Received(1).Send(
      Arg.Is<SendEmailCommand>(c => c.To == EmailAddress),
      Arg.Any<CancellationToken>());
  }

  private static ApplicationUser UserWithOneCartItem()
  {
    var user = new ApplicationUser { Email = EmailAddress };
    user.AddItemToCart(new CartItem(Guid.NewGuid(), 1, 9.99m, "The Hobbit by J.R.R. Tolkien"));

    return user;
  }
}

file static class CheckoutFixture
{
  public static CheckoutCartCommand Command(string emailAddress) =>
    new(emailAddress, Guid.NewGuid(), Guid.NewGuid());

  public static (CheckoutCartHandler Handler, IApplicationUserRepository Repository, IMediator Mediator) Make(
    ApplicationUser user, Guid orderId)
  {
    var repository = Substitute.For<IApplicationUserRepository>();
    repository.GetUserWithCartByEmailAsync(user.Email!).Returns(user);

    var mediator = Substitute.For<IMediator>();
    mediator
      .Send(Arg.Any<CreateOrderCommand>(), Arg.Any<CancellationToken>())
      .Returns(ValueTask.FromResult(Result.Success(new OrderDetailsResponse(orderId))));
    mediator
      .Send(Arg.Any<SendEmailCommand>(), Arg.Any<CancellationToken>())
      .Returns(ValueTask.FromResult(Result.Success(Guid.NewGuid())));

    return (new CheckoutCartHandler(repository, mediator), repository, mediator);
  }
}
