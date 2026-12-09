using Ardalis.Result;
using Mediator;
using NSubstitute;
using RiverBooks.OrderProcessing.Contracts;
using RiverBooks.Users.Domain;
using RiverBooks.Users.Interfaces;
using RiverBooks.Users.UseCases.Cart.AddItem;
using RiverBooks.Users.UseCases.Cart.Checkout;

namespace RiverBooks.Users.Tests.UseCases.Cart.Checkout;

public class CheckoutCartHandler_UnknownUser
{
  [Fact]
  public async Task ReturnsUnauthorizedWithoutCreatingOrder_WhenUserIsUnknownAsync()
  {
    // Arrange
    var repository = Substitute.For<IApplicationUserRepository>();
    repository.GetUserWithCartByEmailAsync(Arg.Any<string>()).Returns((ApplicationUser)null!);
    var mediator = Substitute.For<IMediator>();
    var handler = new CheckoutCartHandler(repository, mediator);

    // Act
    var result = await handler.Handle(
      new CheckoutCartCommand("nobody@example.com", Guid.NewGuid(), Guid.NewGuid()), CancellationToken.None);

    // Assert
    result.Status.ShouldBe(ResultStatus.Unauthorized);
    await mediator.DidNotReceive().Send(Arg.Any<CreateOrderCommand>(), Arg.Any<CancellationToken>());
  }
}
