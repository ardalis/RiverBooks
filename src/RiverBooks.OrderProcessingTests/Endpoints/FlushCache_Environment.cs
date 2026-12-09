using FastEndpoints;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using NSubstitute;
using RiverBooks.OrderProcessing.Endpoints;
using RiverBooks.OrderProcessing.Interfaces;
using Shouldly;
using Xunit;

namespace RiverBooks.OrderProcessingTests.Endpoints;

public class FlushCache_Environment
{
  [Theory]
  [InlineData("Development")]
  [InlineData("Testing")]
  public async Task FlushesCache_WhenEnvironmentAllowsItAsync(string environmentName)
  {
    // Arrange
    var cache = Substitute.For<IOrderAddressCache>();
    var endpoint = CreateEndpoint(cache, environmentName, out var httpContext);

    // Act
    await endpoint.HandleAsync(CancellationToken.None);

    // Assert
    await cache.Received(1).FlushAsync();
    httpContext.Response.StatusCode.ShouldBe(StatusCodes.Status200OK);
  }

  [Theory]
  [InlineData("Production")]
  [InlineData("Staging")]
  public async Task Returns404WithoutFlushing_WhenEnvironmentIsNotDevelopmentOrTestingAsync(string environmentName)
  {
    // Arrange
    var cache = Substitute.For<IOrderAddressCache>();
    var endpoint = CreateEndpoint(cache, environmentName, out var httpContext);

    // Act
    await endpoint.HandleAsync(CancellationToken.None);

    // Assert
    await cache.DidNotReceive().FlushAsync();
    httpContext.Response.StatusCode.ShouldBe(StatusCodes.Status404NotFound);
  }

  private static FlushCache CreateEndpoint(IOrderAddressCache cache, string environmentName,
    out DefaultHttpContext httpContext)
  {
    var environment = Substitute.For<IHostEnvironment>();
    environment.EnvironmentName.Returns(environmentName);

    httpContext = new DefaultHttpContext();
    httpContext.Response.Body = new MemoryStream();

    return Factory.Create<FlushCache>(httpContext, cache, environment);
  }
}
