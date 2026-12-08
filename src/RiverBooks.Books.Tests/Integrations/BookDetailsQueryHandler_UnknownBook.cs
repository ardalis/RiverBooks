using Ardalis.Result;
using NSubstitute;
using RiverBooks.Books.Contracts;
using RiverBooks.Books.Integrations;

namespace RiverBooks.Books.Tests.Integrations;

public class BookDetailsQueryHandler_UnknownBook
{
  [Fact]
  public async Task ReturnsNotFound_WhenBookDoesNotExistAsync()
  {
    // Arrange
    var bookId = Guid.NewGuid();
    var repository = Substitute.For<IReadOnlyBookRepository>();
    repository.GetByIdAsync(bookId).Returns((Book?)null);
    var handler = new BookDetailsQueryHandler(repository);

    // Act
    var result = await handler.Handle(new BookDetailsQuery(bookId), CancellationToken.None);

    // Assert
    result.Status.ShouldBe(ResultStatus.NotFound);
  }
}
