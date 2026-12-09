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

// If OrderProcessing rejects the order, the reader must not lose their cart or be told by
// email that they bought something.
public class CheckoutCartHandler_OrderFailed
{
  private const string EmailAddress = "reader@example.com";

  [Fact]
  public async Task ReturnsOrderProcessingFailure_WhenCreateOrderFailsAsync()
  {
    // Arrange
    var (handler, _, _) = OrderFailedFixture.Make(UserWithOneCartItem(), Result.Invalid(new ValidationError("no items")));

    // Act
    var result = await handler.Handle(Command(), CancellationToken.None);

    // Assert
    result.Status.ShouldBe(ResultStatus.Invalid);
    result.ValidationErrors.ShouldHaveSingleItem().ErrorMessage.ShouldBe("no items");
  }

  [Fact]
  public async Task LeavesCartIntactAndUnsaved_WhenCreateOrderFailsAsync()
  {
    // Arrange
    var user = UserWithOneCartItem();
    var (handler, repository, _) = OrderFailedFixture.Make(user, Result.Error("order failed"));

    // Act
    await handler.Handle(Command(), CancellationToken.None);

    // Assert
    user.CartItems.ShouldHaveSingleItem();
    await repository.DidNotReceive().SaveChangesAsync();
  }

  [Fact]
  public async Task SendsNoEmail_WhenCreateOrderFailsAsync()
  {
    // Arrange
    var (handler, _, mediator) = OrderFailedFixture.Make(UserWithOneCartItem(), Result.Error("order failed"));

    // Act
    await handler.Handle(Command(), CancellationToken.None);

    // Assert
    await mediator.DidNotReceive().Send(Arg.Any<SendEmailCommand>(), Arg.Any<CancellationToken>());
  }

  private static CheckoutCartCommand Command() => new(EmailAddress, Guid.NewGuid(), Guid.NewGuid());

  private static ApplicationUser UserWithOneCartItem()
  {
    var user = new ApplicationUser { Email = EmailAddress };
    user.AddItemToCart(new CartItem(Guid.NewGuid(), 1, 9.99m, "The Hobbit by J.R.R. Tolkien"));

    return user;
  }
}

file static class OrderFailedFixture
{
  public static (CheckoutCartHandler Handler, IApplicationUserRepository Repository, IMediator Mediator) Make(
    ApplicationUser user, Result<OrderDetailsResponse> createOrderResult)
  {
    var repository = Substitute.For<IApplicationUserRepository>();
    repository.GetUserWithCartByEmailAsync(user.Email!).Returns(user);

    var mediator = Substitute.For<IMediator>();
    mediator
      .Send(Arg.Any<CreateOrderCommand>(), Arg.Any<CancellationToken>())
      .Returns(ValueTask.FromResult(createOrderResult));

    return (new CheckoutCartHandler(repository, mediator), repository, mediator);
  }
}
