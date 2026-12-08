using FastEndpoints.Testing;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using RiverBooks.Books;
using RiverBooks.Users.Data;
using Testcontainers.MsSql;

namespace RiverBooks.Users.Tests.Endpoints;

// Runs the whole web app against a throwaway SQL Server container. Cart endpoints need both
// the Users database (the user and their cart) and the Books database (book lookups through
// BookDetailsQuery), so each gets its own database in the container. The connection strings
// are supplied as configuration, the same way the app receives them, so this fixture does not
// depend on the Books module's internals.
// Each test class gets its own container, so the WAF must not be cached across classes.
[DisableWafCache]
public class Fixture : AppFixture<Program>
{
  private const string SqlPassword = "yourStrong(!)Password";
  private const string SqlServerImage = "mcr.microsoft.com/mssql/server:2022-CU14-ubuntu-22.04";
  private const int MaxAttempts = 5;

  // BookDbContext is internal to the Books module; resolve it by name rather than
  // granting this test project access to another module's internals.
  private static readonly Type BookDbContextType = typeof(BookModuleServiceExtensions).Assembly
    .GetType("RiverBooks.Books.Data.BookDbContext", throwOnError: true)!;

  private readonly MsSqlContainer _dbContainer = new MsSqlBuilder(SqlServerImage)
    .WithPassword(SqlPassword)
    .Build();
  private readonly SemaphoreSlim _setupLock = new(1, 1);
  private readonly string _databaseSuffix = Guid.NewGuid().ToString("N");

  private string? _booksConnectionString;
  private string? _usersConnectionString;
  private bool _databasesMigrated;

  protected override async ValueTask PreSetupAsync()
  {
    await _dbContainer.StartAsync();
    await WaitForSqlServerAsync(_dbContainer.GetConnectionString());

    _booksConnectionString = ConnectionStringFor($"RiverBooksBooks_{_databaseSuffix}");
    _usersConnectionString = ConnectionStringFor($"RiverBooksUsers_{_databaseSuffix}");
  }

  protected override void ConfigureApp(IWebHostBuilder builder)
  {
    builder.UseSetting("ConnectionStrings:BooksConnectionString", _booksConnectionString);
    builder.UseSetting("ConnectionStrings:UsersConnectionString", _usersConnectionString);
  }

  protected override async ValueTask SetupAsync()
  {
    if (_databasesMigrated)
    {
      return;
    }

    await _setupLock.WaitAsync();
    try
    {
      if (_databasesMigrated)
      {
        return;
      }

      using var scope = Services.CreateScope();
      await MigrateWithRetryAsync((DbContext)scope.ServiceProvider.GetRequiredService(BookDbContextType));
      await MigrateWithRetryAsync(scope.ServiceProvider.GetRequiredService<UsersDbContext>());
      _databasesMigrated = true;
    }
    finally
    {
      _setupLock.Release();
    }
  }

  protected override async ValueTask TearDownAsync()
  {
    await _dbContainer.DisposeAsync();
  }

  private string ConnectionStringFor(string databaseName) =>
    new SqlConnectionStringBuilder(_dbContainer.GetConnectionString())
    {
      InitialCatalog = databaseName,
      TrustServerCertificate = true
    }.ConnectionString;

  private static async Task WaitForSqlServerAsync(string connectionString)
  {
    for (var attempt = 1; ; attempt++)
    {
      try
      {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        return;
      }
      catch (SqlException) when (attempt < MaxAttempts)
      {
        await Task.Delay(TimeSpan.FromSeconds(attempt));
      }
    }
  }

  private static async Task MigrateWithRetryAsync(DbContext dbContext)
  {
    for (var attempt = 1; ; attempt++)
    {
      try
      {
        await dbContext.Database.MigrateAsync();
        return;
      }
      catch (SqlException ex) when (attempt < MaxAttempts && IsRetriable(ex))
      {
        await Task.Delay(TimeSpan.FromSeconds(attempt));
      }
    }
  }

  private static bool IsRetriable(SqlException ex)
  {
    return ex.Number is 1801 or 53 or 64 or 233 or 4060
      || ex.Message.Contains("transport-level error", StringComparison.OrdinalIgnoreCase)
      || ex.Message.Contains("network-related", StringComparison.OrdinalIgnoreCase);
  }
}
