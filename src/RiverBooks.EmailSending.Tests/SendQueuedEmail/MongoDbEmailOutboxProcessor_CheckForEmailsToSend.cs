using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using MongoDB.Driver;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using RiverBooks.EmailSending.SendQueuedEmail;
using RiverBooks.EmailSending.Tests.Infrastructure;

namespace RiverBooks.EmailSending.Tests.SendQueuedEmail;

public class MongoDbEmailOutboxProcessor_CheckForEmailsToSend(MongoDbFixture mongo)
  : IClassFixture<MongoDbFixture>
{
  private readonly IMongoCollection<EmailOutboxEntity> _collection = mongo.NewOutboxCollection();
  private readonly ISendEmail _emailSender = Substitute.For<ISendEmail>();
  private readonly FakeLogger<MongoDbEmailOutboxProcessor> _logger = new();

  private MongoDbEmailOutboxProcessor CreateProcessor() => new(_collection, _emailSender, _logger);

  private static EmailOutboxEntity NewEmail(DateTime? processed = null) => new()
  {
    Id = Guid.NewGuid(),
    To = "reader@test.com",
    From = "donotreply@test.com",
    Subject = "Your order",
    Body = "Thanks for your order!",
    DateTimeUtcProcessed = processed,
  };

  private async Task<EmailOutboxEntity> ReloadAsync(Guid id) =>
    await _collection.Find(e => e.Id == id).SingleAsync(TestContext.Current.CancellationToken);

  [Fact]
  public async Task SendsUnprocessedEmailAndMarksItProcessedAsync()
  {
    // Arrange
    var email = NewEmail();
    await _collection.InsertOneAsync(email, cancellationToken: TestContext.Current.CancellationToken);
    var before = DateTime.UtcNow;

    // Act
    await CreateProcessor().CheckForEmailsToSend();
    var after = DateTime.UtcNow;

    // Assert
    await _emailSender.Received(1).SendEmailAsync(email.To, email.From, email.Subject, email.Body);
    var processed = (await ReloadAsync(email.Id)).DateTimeUtcProcessed;
    processed.ShouldNotBeNull();
    // Mongo stores milliseconds, so allow for truncation of the lower bound.
    processed.Value.ShouldBeInRange(before.AddMilliseconds(-1), after.AddMilliseconds(1));
  }

  [Fact]
  public async Task LogsErrorAndLeavesEmailUnprocessed_WhenSendingFailsAsync()
  {
    // Arrange
    var email = NewEmail();
    await _collection.InsertOneAsync(email, cancellationToken: TestContext.Current.CancellationToken);
    _emailSender
      .SendEmailAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>())
      .ThrowsAsync(new InvalidOperationException("SMTP server unavailable"));

    // Act
    await CreateProcessor().CheckForEmailsToSend();

    // Assert
    (await ReloadAsync(email.Id)).DateTimeUtcProcessed.ShouldBeNull();
    var error = _logger.Collector.GetSnapshot()
      .Where(r => r.Level == LogLevel.Error).ShouldHaveSingleItem();
    error.Message.ShouldContain("SMTP server unavailable");
  }

  [Fact]
  public async Task RetriesEmailOnNextPass_AfterSendingFailedAsync()
  {
    // Arrange
    var email = NewEmail();
    await _collection.InsertOneAsync(email, cancellationToken: TestContext.Current.CancellationToken);
    _emailSender
      .SendEmailAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>())
      .Returns(
        _ => throw new InvalidOperationException("SMTP server unavailable"),
        _ => Task.CompletedTask);
    var processor = CreateProcessor();

    // Act
    await processor.CheckForEmailsToSend();
    await processor.CheckForEmailsToSend();

    // Assert
    await _emailSender.Received(2).SendEmailAsync(email.To, email.From, email.Subject, email.Body);
    (await ReloadAsync(email.Id)).DateTimeUtcProcessed.ShouldNotBeNull();
  }

  [Fact]
  public async Task DoesNotResendEmailThatWasAlreadyProcessedAsync()
  {
    // Arrange
    var email = NewEmail(processed: DateTime.UtcNow.AddMinutes(-5));
    await _collection.InsertOneAsync(email, cancellationToken: TestContext.Current.CancellationToken);

    // Act
    await CreateProcessor().CheckForEmailsToSend();

    // Assert
    await _emailSender.DidNotReceiveWithAnyArgs().SendEmailAsync(default!, default!, default!, default!);
  }
}
