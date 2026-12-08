using Ardalis.Result;
using NSubstitute;
using RiverBooks.Books.Contracts;
using RiverBooks.Books.Integrations;

namespace RiverBooks.Books.Tests.Integrations;

public class BookDetailsQueryHandler_KnownBook
{
  [Fact]
  public async Task ReturnsBookDetails_WhenBookExistsAsync()
  {
    // Arrange
    var bookId = Guid.NewGuid();
    var repository = Substitute.For<IReadOnlyBookRepository>();
    repository.GetByIdAsync(bookId).Returns(new Book(bookId, "The Hobbit", "J.R.R. Tolkien", 9.99m));
    var handler = new BookDetailsQueryHandler(repository);

    // Act
    var result = await handler.Handle(new BookDetailsQuery(bookId), CancellationToken.None);

    // Assert
    result.Status.ShouldBe(ResultStatus.Ok);
    result.Value.ShouldBe(new BookDetailsResponse(bookId, "The Hobbit", "J.R.R. Tolkien", 9.99m));
  }
}
