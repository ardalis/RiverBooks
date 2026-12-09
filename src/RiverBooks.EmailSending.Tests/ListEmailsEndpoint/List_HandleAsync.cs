using FastEndpoints;
using RiverBooks.EmailSending.ListEmailsEndpoint;
using RiverBooks.EmailSending.Tests.Infrastructure;

namespace RiverBooks.EmailSending.Tests.ListEmailsEndpoint;

public class List_HandleAsync(MongoDbFixture mongo) : IClassFixture<MongoDbFixture>
{
  [Fact]
  public async Task ReturnsAllQueuedEmailsWithCountAsync()
  {
    // Arrange
    var collection = mongo.NewOutboxCollection();
    var unsent = new EmailOutboxEntity { Id = Guid.NewGuid(), To = "a@test.com", Subject = "One" };
    var sent = new EmailOutboxEntity
    {
      Id = Guid.NewGuid(),
      To = "b@test.com",
      Subject = "Two",
      DateTimeUtcProcessed = DateTime.UtcNow,
    };
    var another = new EmailOutboxEntity { Id = Guid.NewGuid(), To = "c@test.com", Subject = "Three" };
    await collection.InsertManyAsync([unsent, sent, another], cancellationToken: TestContext.Current.CancellationToken);
    var endpoint = Factory.Create<List>(collection);

    // Act
    await endpoint.HandleAsync(TestContext.Current.CancellationToken);

    // Assert
    endpoint.Response.Count.ShouldBe(3);
    endpoint.Response.Emails.Select(e => e.Id).ShouldBe([unsent.Id, sent.Id, another.Id], ignoreOrder: true);
  }
}
