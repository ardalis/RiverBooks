using Ardalis.Result;
using Mediator;
using NSubstitute;
using RiverBooks.Books.Contracts;
using RiverBooks.Users.Domain;
using RiverBooks.Users.Interfaces;
using RiverBooks.Users.UseCases.Cart.AddItem;

namespace RiverBooks.Users.Tests.UseCases.Cart.AddItem;

public class AddItemToCartHandler_KnownBook
{
  private const string EmailAddress = "reader@example.com";

  [Fact]
  public async Task AddsItemWithBookDetailsAndSaves_WhenBookIsFoundAsync()
  {
    // Arrange
    var bookId = Guid.NewGuid();
    var user = new ApplicationUser { Email = EmailAddress };
    var repository = Substitute.For<IApplicationUserRepository>();
    repository.GetUserWithCartByEmailAsync(EmailAddress).Returns(user);
    var mediator = Substitute.For<IMediator>();
    mediator
      .Send(Arg.Is<BookDetailsQuery>(q => q.BookId == bookId), Arg.Any<CancellationToken>())
      .Returns(ValueTask.FromResult(Result.Success(new BookDetailsResponse(bookId, "The Hobbit", "J.R.R. Tolkien", 9.99m))));
    var handler = new AddItemToCartHandler(repository, mediator);

    // Act
    var result = await handler.Handle(new AddItemToCartCommand(bookId, 2, EmailAddress), CancellationToken.None);

    // Assert
    result.Status.ShouldBe(ResultStatus.Ok);
    var item = user.CartItems.ShouldHaveSingleItem();
    item.BookId.ShouldBe(bookId);
    item.Quantity.ShouldBe(2);
    item.UnitPrice.ShouldBe(9.99m);
    item.Description.ShouldBe("The Hobbit by J.R.R. Tolkien");
    await repository.Received(1).SaveChangesAsync();
  }
}
