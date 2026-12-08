using Ardalis.Result;
using Mediator;
using NSubstitute;
using RiverBooks.Books.Contracts;
using RiverBooks.Users.Domain;
using RiverBooks.Users.Interfaces;
using RiverBooks.Users.UseCases.Cart.AddItem;

namespace RiverBooks.Users.Tests.UseCases.Cart.AddItem;

public class AddItemToCartHandler_UnknownBook
{
  private const string EmailAddress = "reader@example.com";

  [Fact]
  public async Task ReturnsNotFound_WhenBookDetailsQueryReturnsNotFoundAsync()
  {
    // Arrange
    var user = new ApplicationUser { Email = EmailAddress };
    var repository = RepositoryReturning(user);
    var handler = new AddItemToCartHandler(repository, MediatorReturning(Result.NotFound()));

    // Act
    var result = await handler.Handle(
      new AddItemToCartCommand(Guid.NewGuid(), 1, EmailAddress), CancellationToken.None);

    // Assert
    result.Status.ShouldBe(ResultStatus.NotFound);
    user.CartItems.ShouldBeEmpty();
    await repository.DidNotReceive().SaveChangesAsync();
  }

  [Fact]
  public async Task ReturnsError_WhenBookDetailsQueryFailsForAnotherReasonAsync()
  {
    // Arrange
    var user = new ApplicationUser { Email = EmailAddress };
    var repository = RepositoryReturning(user);
    var handler = new AddItemToCartHandler(repository, MediatorReturning(Result.Error("lookup failed")));

    // Act
    var result = await handler.Handle(
      new AddItemToCartCommand(Guid.NewGuid(), 1, EmailAddress), CancellationToken.None);

    // Assert
    result.Status.ShouldBe(ResultStatus.Error);
    result.Errors.ShouldBe(["lookup failed"]);
    user.CartItems.ShouldBeEmpty();
    await repository.DidNotReceive().SaveChangesAsync();
  }

  [Fact]
  public async Task ReturnsUnauthorized_WhenUserIsUnknownAsync()
  {
    // Arrange
    var repository = RepositoryReturning(null);
    var mediator = Substitute.For<IMediator>();
    var handler = new AddItemToCartHandler(repository, mediator);

    // Act
    var result = await handler.Handle(
      new AddItemToCartCommand(Guid.NewGuid(), 1, EmailAddress), CancellationToken.None);

    // Assert
    result.Status.ShouldBe(ResultStatus.Unauthorized);
    await mediator.DidNotReceive().Send(Arg.Any<BookDetailsQuery>(), Arg.Any<CancellationToken>());
  }

  private static IApplicationUserRepository RepositoryReturning(ApplicationUser? user)
  {
    var repository = Substitute.For<IApplicationUserRepository>();
    repository.GetUserWithCartByEmailAsync(EmailAddress).Returns(user!);

    return repository;
  }

  private static IMediator MediatorReturning(Result<BookDetailsResponse> result)
  {
    var mediator = Substitute.For<IMediator>();
    mediator
      .Send(Arg.Any<BookDetailsQuery>(), Arg.Any<CancellationToken>())
      .Returns(ValueTask.FromResult(result));

    return mediator;
  }
}
