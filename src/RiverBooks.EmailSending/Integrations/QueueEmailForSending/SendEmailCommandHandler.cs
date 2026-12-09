using Ardalis.Result;
using Mediator;
using MongoDB.Driver;
using RiverBooks.EmailSending.Contracts;

namespace RiverBooks.EmailSending.Integrations.QueueEmailForSending;

public class SendEmailCommandHandler : IRequestHandler<SendEmailCommand, Result<Guid>>
{
  private readonly IMongoCollection<EmailOutboxEntity> _emailEntityCollection;

  public SendEmailCommandHandler(IMongoCollection<EmailOutboxEntity> emailEntityCollection)
  {
    _emailEntityCollection = emailEntityCollection;
  }

  public async ValueTask<Result<Guid>> Handle(SendEmailCommand request, CancellationToken ct)
  {
    // we're just storing in the outbox and returning the generated id
    var id = Guid.NewGuid();

    var emailEntity = new EmailOutboxEntity
    {
      Id = id,
      To = request.To,
      From = request.From,
      Subject = request.Subject,
      Body = request.Body
    };
    await _emailEntityCollection.InsertOneAsync(emailEntity);

    return id;
  }
}
