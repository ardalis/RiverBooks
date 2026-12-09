using FastEndpoints;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using RiverBooks.OrderProcessing.Interfaces;

namespace RiverBooks.OrderProcessing.Endpoints;

/// <summary>
/// Flushes the Redis database behind the order address cache. Used for testing only: outside
/// the Development and Testing environments it returns 404 Not Found, does nothing, and is left
/// out of the API description.
/// </summary>
internal class FlushCache : EndpointWithoutRequest
{
  internal const string TestingEnvironmentName = "Testing";

  private readonly IOrderAddressCache _addressCache;
  private readonly IHostEnvironment _environment;

  public FlushCache(IOrderAddressCache addressCache, IHostEnvironment environment)
  {
    _addressCache = addressCache;
    _environment = environment;
  }

  public override void Configure()
  {
    Post("/flushcache");
    AllowAnonymous();

    if (!IsAvailableIn(_environment))
    {
      Description(b => b.ExcludeFromDescription());
    }
  }

  public override async Task HandleAsync(
    CancellationToken ct = default)
  {
    if (!IsAvailableIn(_environment))
    {
      await HttpContext.Response.SendNotFoundAsync(ct);
      return;
    }

    await _addressCache.FlushAsync();
  }

  internal static bool IsAvailableIn(IHostEnvironment environment) =>
    environment.IsDevelopment() || environment.IsEnvironment(TestingEnvironmentName);
}
