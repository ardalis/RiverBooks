using Ardalis.Result;
using Mediator;
using Microsoft.Extensions.Logging.Testing;
using NSubstitute;
using RiverBooks.Books.Contracts;
using RiverBooks.OrderProcessing.Contracts;
using RiverBooks.Reporting.Integrations;

namespace RiverBooks.Reporting.Tests.Integrations;

public class NewOrderCreatedIngestionHandler_BookFound
{
  [Fact]
  public async Task RecordsSaleWithOrderDateBookDetailsAndTotals_WhenBookIsFoundAsync()
  {
    // Arrange
    var bookId = Guid.NewGuid();
    // The event stamps its own DateCreated with "now"; use a different year and month so
    // reading the wrong date fails whenever the test runs.
    var now = DateTimeOffset.Now;
    var orderDate = new DateTimeOffset(now.Year - 1, now.Month % 12 + 1, 14, 10, 0, 0, TimeSpan.Zero);
    var order = new OrderDetailsDto
    {
      OrderId = Guid.NewGuid(),
      UserId = Guid.NewGuid(),
      DateCreated = orderDate,
      OrderItems = [new OrderItemDetails(bookId, 3, 12.50m, "description")],
    };
    using var cts = new CancellationTokenSource();
    var ingestionService = Substitute.For<IOrderIngestionService>();
    var mediator = Substitute.For<IMediator>();
    mediator
      .Send(Arg.Is<BookDetailsQuery>(q => q.BookId == bookId), cts.Token)
      .Returns(ValueTask.FromResult(Result.Success(
        new BookDetailsResponse(bookId, "The Hobbit", "J.R.R. Tolkien", 9.99m))));
    var handler = new NewOrderCreatedIngestionHandler(
      new FakeLogger<NewOrderCreatedIngestionHandler>(), ingestionService, mediator);

    // Act
    await handler.Handle(new OrderCreatedIntegrationEvent(order), cts.Token);

    // Assert
    var sale = (BookSale)ingestionService.ReceivedCalls().ShouldHaveSingleItem().GetArguments()[0]!;
    sale.BookId.ShouldBe(bookId);
    sale.Title.ShouldBe("The Hobbit");
    sale.Author.ShouldBe("J.R.R. Tolkien");
    sale.Year.ShouldBe(orderDate.Year);
    sale.Month.ShouldBe(orderDate.Month);
    sale.UnitsSold.ShouldBe(3);
    sale.TotalSales.ShouldBe(37.50m);
  }
}
