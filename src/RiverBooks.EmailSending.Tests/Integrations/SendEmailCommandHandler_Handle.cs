using MongoDB.Driver;
using RiverBooks.EmailSending.Contracts;
using RiverBooks.EmailSending.Integrations.QueueEmailForSending;
using RiverBooks.EmailSending.Tests.Infrastructure;

namespace RiverBooks.EmailSending.Tests.Integrations;

public class SendEmailCommandHandler_Handle(MongoDbFixture mongo) : IClassFixture<MongoDbFixture>
{
  [Fact]
  public async Task StoresUnprocessedEmailInOutboxAndReturnsItsIdAsync()
  {
    // Arrange
    var collection = mongo.NewOutboxCollection();
    var handler = new SendEmailCommandHandler(collection);
    var command = new SendEmailCommand
    {
      To = "reader@test.com",
      From = "donotreply@test.com",
      Subject = "Your order",
      Body = "Thanks for your order!",
    };

    // Act
    var result = await handler.Handle(command, TestContext.Current.CancellationToken);

    // Assert
    result.IsSuccess.ShouldBeTrue();
    var stored = (await collection.Find(FilterDefinition<EmailOutboxEntity>.Empty)
      .ToListAsync(TestContext.Current.CancellationToken)).ShouldHaveSingleItem();
    stored.Id.ShouldBe(result.Value);
    stored.To.ShouldBe(command.To);
    stored.From.ShouldBe(command.From);
    stored.Subject.ShouldBe(command.Subject);
    stored.Body.ShouldBe(command.Body);
    stored.DateTimeUtcProcessed.ShouldBeNull();
  }
}
