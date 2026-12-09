using MongoDB.Driver;
using Testcontainers.MongoDb;

namespace RiverBooks.EmailSending.Tests.Infrastructure;

// A throwaway MongoDB container shared by the tests in a class. Each test asks for its own
// collection, so tests never see each other's emails.
public class MongoDbFixture : IAsyncLifetime
{
  private const string MongoImage = "mongo:7.0.14"; // the devcontainer runs mongo:7

  private readonly MongoDbContainer _container = new MongoDbBuilder(MongoImage).Build();

  private MongoClient? _client;
  private IMongoDatabase _database = null!;

  public async ValueTask InitializeAsync()
  {
    await _container.StartAsync();
    _client = new MongoClient(_container.GetConnectionString());
    _database = _client.GetDatabase("RiverBooksEmailTests");
  }

  public IMongoCollection<EmailOutboxEntity> NewOutboxCollection() =>
    _database.GetCollection<EmailOutboxEntity>($"EmailOutbox_{Guid.NewGuid():N}");

  public async ValueTask DisposeAsync()
  {
    _client?.Dispose();
    await _container.DisposeAsync();
  }
}
