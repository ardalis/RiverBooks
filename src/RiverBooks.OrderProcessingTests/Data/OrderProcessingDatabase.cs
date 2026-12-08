using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using RiverBooks.OrderProcessing.Infrastructure.Data;
using Testcontainers.MsSql;
using Xunit;

namespace RiverBooks.OrderProcessingTests.Data;

// A migrated OrderProcessing database in a throwaway SQL Server container. Tests build
// OrderProcessingDbContext directly (no web host, no domain event dispatcher) because they
// are about how EF Core saves and materializes the domain entities, not about HTTP.
public class OrderProcessingDatabase : IAsyncLifetime
{
  private const string SqlPassword = "yourStrong(!)Password";
  private const string SqlServerImage = "mcr.microsoft.com/mssql/server:2022-CU14-ubuntu-22.04";
  private const int MaxAttempts = 5;

  private readonly MsSqlContainer _dbContainer = new MsSqlBuilder(SqlServerImage)
    .WithPassword(SqlPassword)
    .Build();

  private string _connectionString = string.Empty;

  public async ValueTask InitializeAsync()
  {
    await _dbContainer.StartAsync();

    _connectionString = new SqlConnectionStringBuilder(_dbContainer.GetConnectionString())
    {
      InitialCatalog = $"RiverBooksOrderProcessing_{Guid.NewGuid():N}",
      TrustServerCertificate = true
    }.ConnectionString;

    await using var dbContext = CreateDbContext();
    await MigrateWithRetryAsync(dbContext);
  }

  public async ValueTask DisposeAsync()
  {
    await _dbContainer.DisposeAsync();
    GC.SuppressFinalize(this);
  }

  internal OrderProcessingDbContext CreateDbContext() =>
    new(new DbContextOptionsBuilder<OrderProcessingDbContext>()
      .UseSqlServer(_connectionString)
      .Options, dispatcher: null);

  private static async Task MigrateWithRetryAsync(DbContext dbContext)
  {
    for (var attempt = 1; ; attempt++)
    {
      try
      {
        await dbContext.Database.MigrateAsync();
        return;
      }
      catch (SqlException) when (attempt < MaxAttempts)
      {
        await Task.Delay(TimeSpan.FromSeconds(attempt));
      }
    }
  }
}
