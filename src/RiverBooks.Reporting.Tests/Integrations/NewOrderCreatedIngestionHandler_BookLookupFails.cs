using Ardalis.Result;
using Mediator;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using NSubstitute;
using RiverBooks.Books.Contracts;
using RiverBooks.OrderProcessing.Contracts;
using RiverBooks.Reporting.Integrations;

namespace RiverBooks.Reporting.Tests.Integrations;

public class NewOrderCreatedIngestionHandler_BookLookupFails
{
  [Theory]
  [InlineData(ResultStatus.NotFound)]
  [InlineData(ResultStatus.Error)]
  public async Task SkipsFailedItemAndIngestsTheRest_WhenOneBookLookupFailsAsync(ResultStatus failure)
  {
    // Arrange
    var firstBookId = Guid.NewGuid();
    var missingBookId = Guid.NewGuid();
    var lastBookId = Guid.NewGuid();
    var order = new OrderDetailsDto
    {
      OrderId = Guid.NewGuid(),
      UserId = Guid.NewGuid(),
      DateCreated = new DateTimeOffset(2025, 3, 14, 10, 0, 0, TimeSpan.Zero),
      OrderItems =
      [
        new OrderItemDetails(firstBookId, 1, 10m, "first"),
        new OrderItemDetails(missingBookId, 2, 20m, "missing"),
        new OrderItemDetails(lastBookId, 3, 30m, "last"),
      ],
    };
    var mediator = Substitute.For<IMediator>();
    ReturnsBook(mediator, firstBookId);
    mediator
      .Send(Arg.Is<BookDetailsQuery>(q => q.BookId == missingBookId), Arg.Any<CancellationToken>())
      .Returns(ValueTask.FromResult(failure == ResultStatus.NotFound
        ? Result<BookDetailsResponse>.NotFound()
        : Result<BookDetailsResponse>.Error("lookup failed")));
    ReturnsBook(mediator, lastBookId);
    var ingestionService = Substitute.For<IOrderIngestionService>();
    var logger = new FakeLogger<NewOrderCreatedIngestionHandler>();
    var handler = new NewOrderCreatedIngestionHandler(logger, ingestionService, mediator);

    // Act
    await handler.Handle(new OrderCreatedIntegrationEvent(order), CancellationToken.None);

    // Assert
    var sales = ingestionService.ReceivedCalls()
      .Select(call => (BookSale)call.GetArguments()[0]!)
      .ToList();
    sales.Select(s => (s.BookId, s.UnitsSold, s.TotalSales)).ShouldBe(
    [
      (firstBookId, 1, 10m),
      (lastBookId, 3, 90m),
    ]);

    var warning = logger.Collector.GetSnapshot()
      .Where(r => r.Level == LogLevel.Warning)
      .ShouldHaveSingleItem();
    warning.Message.ShouldContain(missingBookId.ToString());
  }

  private static void ReturnsBook(IMediator mediator, Guid bookId)
  {
    mediator
      .Send(Arg.Is<BookDetailsQuery>(q => q.BookId == bookId), Arg.Any<CancellationToken>())
      .Returns(ValueTask.FromResult(Result.Success(
        new BookDetailsResponse(bookId, "Some Title", "Some Author", 9.99m))));
  }
}
