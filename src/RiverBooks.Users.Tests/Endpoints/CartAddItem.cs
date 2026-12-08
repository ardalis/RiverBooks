using System.Net;
using System.Net.Http.Headers;
using FastEndpoints;
using FastEndpoints.Testing;
using RiverBooks.Users.CartEndpoints;
using RiverBooks.Users.UserEndpoints;

namespace RiverBooks.Users.Tests.Endpoints;

public class CartAddItem(Fixture fixture) : TestBase<Fixture>
{
  private const string Password = "Pa$$w0rd!";
  private static readonly Guid TheFellowshipOfTheRingId = Guid.Parse("A89F6CD7-4693-457B-9009-02205DBBFE45");

  [Fact]
  public async Task ReturnsNotFoundAndAddsNothingForUnknownBookAsync()
  {
    var client = await CreateAuthenticatedClientAsync();

    var addResult = await client.POSTAsync<AddItem, AddCartItemRequest>(
      new AddCartItemRequest(Guid.NewGuid(), 1));

    addResult.StatusCode.ShouldBe(HttpStatusCode.NotFound);

    var cart = await client.GETAsync<ListCartItems, CartResponse>();
    cart.Response.EnsureSuccessStatusCode();
    cart.Result.CartItems.ShouldBeEmpty();
  }

  [Fact]
  public async Task ReturnsOkAndAddsItemForKnownBookAsync()
  {
    var client = await CreateAuthenticatedClientAsync();

    var addResult = await client.POSTAsync<AddItem, AddCartItemRequest>(
      new AddCartItemRequest(TheFellowshipOfTheRingId, 2));

    addResult.StatusCode.ShouldBe(HttpStatusCode.OK);

    var cart = await client.GETAsync<ListCartItems, CartResponse>();
    cart.Response.EnsureSuccessStatusCode();
    var item = cart.Result.CartItems.ShouldHaveSingleItem();
    item.BookId.ShouldBe(TheFellowshipOfTheRingId);
    item.Quantity.ShouldBe(2);
  }

  private async Task<HttpClient> CreateAuthenticatedClientAsync()
  {
    var email = $"reader-{Guid.NewGuid():N}@example.com";

    var createResult = await fixture.Client.POSTAsync<Create, CreateUserRequest>(
      new CreateUserRequest(email, Password));
    createResult.EnsureSuccessStatusCode();

    var loginResult = await fixture.Client.POSTAsync<Login, UserLoginRequest, string>(
      new UserLoginRequest(email, Password));
    loginResult.Response.EnsureSuccessStatusCode();

    return fixture.CreateClient(c =>
      c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", loginResult.Result));
  }
}
