using System.Net;
using FastEndpoints;
using FastEndpoints.Testing;
using RiverBooks.Books.BookEndpoints;

namespace RiverBooks.Books.Tests.Endpoints;

public class BookUpdatePrice(Fixture fixture) : TestBase<Fixture>
{
  private static readonly Guid TheTwoTowersId = Guid.Parse("E4FA19BF-6981-4E50-A542-7C9B26E9EC31");

  [Fact]
  public async Task ReturnsUpdatedBookForKnownIdAsync()
  {
    var request = new UpdateBookPriceRequest(TheTwoTowersId, 12.34m);
    var testResult = await fixture.Client.POSTAsync<UpdatePrice, UpdateBookPriceRequest, BookDto>(request);

    testResult.Response.EnsureSuccessStatusCode();
    testResult.Result.Id.ShouldBe(TheTwoTowersId);
    testResult.Result.Price.ShouldBe(12.34m);

    var stored = await fixture.Client.GETAsync<GetById, GetByIdRequest, BookDto>(
      new GetByIdRequest { Id = TheTwoTowersId });
    stored.Response.EnsureSuccessStatusCode();
    stored.Result.Price.ShouldBe(12.34m);
  }

  [Fact]
  public async Task ReturnsNotFoundForUnknownIdAsync()
  {
    var request = new UpdateBookPriceRequest(Guid.NewGuid(), 12.34m);
    var testResult = await fixture.Client.POSTAsync<UpdatePrice, UpdateBookPriceRequest, BookDto>(request);

    testResult.Response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
  }
}
