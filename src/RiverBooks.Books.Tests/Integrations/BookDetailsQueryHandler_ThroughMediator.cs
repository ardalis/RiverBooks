using Ardalis.Result;
using FastEndpoints.Testing;
using Mediator;
using Microsoft.Extensions.DependencyInjection;
using RiverBooks.Books.Contracts;
using RiverBooks.Books.Tests.Endpoints;

namespace RiverBooks.Books.Tests.Integrations;

// Sends BookDetailsQuery through the real Mediator pipeline, the way other modules do.
public class BookDetailsQueryHandler_ThroughMediator(Fixture fixture) : TestBase<Fixture>
{
  [Fact]
  public async Task ReturnsNotFoundForUnknownBookAsync()
  {
    using var scope = fixture.Services.CreateScope();
    var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

    var result = await mediator.Send(new BookDetailsQuery(Guid.NewGuid()), TestContext.Current.CancellationToken);

    result.Status.ShouldBe(ResultStatus.NotFound);
  }

  [Fact]
  public async Task ReturnsDetailsForKnownBookAsync()
  {
    var knownId = Guid.Parse("A89F6CD7-4693-457B-9009-02205DBBFE45");
    using var scope = fixture.Services.CreateScope();
    var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

    var result = await mediator.Send(new BookDetailsQuery(knownId), TestContext.Current.CancellationToken);

    result.Status.ShouldBe(ResultStatus.Ok);
    result.Value.Title.ShouldBe("The Fellowship of the Ring");
  }
}
