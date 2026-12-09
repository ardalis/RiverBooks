using Microsoft.EntityFrameworkCore;
using RiverBooks.Users.Domain;

namespace RiverBooks.Users.Tests.Data;

// CartItem has no parameterless constructor, so EF Core materializes it through its public
// constructor (guard clauses included). These tests prove the round trip still works against
// a real database, with the domain-only DomainEvents property ignored by the model.
public class ApplicationUserPersistence(UsersDatabase database) : IClassFixture<UsersDatabase>
{
  [Fact]
  public async Task LoadsCartItemSavedWithUserAsync()
  {
    var user = NewUser();
    var cartItem = new CartItem(Guid.NewGuid(), 3, 12.34m, "The Hobbit by J.R.R. Tolkien");
    user.AddItemToCart(cartItem);
    await SaveAsync(user);

    await using var dbContext = database.CreateDbContext();
    var loaded = await dbContext.ApplicationUsers
      .Include(u => u.CartItems)
      .SingleAsync(u => u.Id == user.Id, TestContext.Current.CancellationToken);

    var loadedItem = loaded.CartItems.ShouldHaveSingleItem();
    loadedItem.Id.ShouldBe(cartItem.Id);
    loadedItem.BookId.ShouldBe(cartItem.BookId);
    loadedItem.Quantity.ShouldBe(3);
    loadedItem.UnitPrice.ShouldBe(12.34m);
    loadedItem.Description.ShouldBe("The Hobbit by J.R.R. Tolkien");
  }

  [Fact]
  public async Task LoadsAddressSavedWithUserAsync()
  {
    var user = NewUser();
    var address = new Address("123 Main St", "Apt 4", "Kent", "OH", "44240", "USA");
    var userAddress = user.AddAddress(address);
    await SaveAsync(user);

    await using var dbContext = database.CreateDbContext();
    var loaded = await dbContext.ApplicationUsers
      .Include(u => u.Addresses)
      .SingleAsync(u => u.Id == user.Id, TestContext.Current.CancellationToken);

    var loadedAddress = loaded.Addresses.ShouldHaveSingleItem();
    loadedAddress.Id.ShouldBe(userAddress.Id);
    loadedAddress.UserId.ShouldBe(user.Id);
    loadedAddress.StreetAddress.ShouldBe(address);
  }

  // Accepted behavior change from #48: because EF Core now builds CartItem through its public
  // constructor, the guard clauses run on load and the domain model refuses invalid stored state.
  // Rows created before the CartItemDescription migration defaulted Description to "".
  [Fact]
  public async Task RefusesToLoadCartItemWithEmptyDescriptionAsync()
  {
    var user = NewUser();
    await SaveAsync(user);

    await using (var insertContext = database.CreateDbContext())
    {
      await insertContext.Database.ExecuteSqlAsync(
        $"""
        INSERT INTO [Users].[CartItem] ([Id], [ApplicationUserId], [BookId], [Quantity], [UnitPrice], [Description])
        VALUES ({Guid.NewGuid()}, {user.Id}, {Guid.NewGuid()}, 1, 10.00, '')
        """,
        TestContext.Current.CancellationToken);
    }

    await using var dbContext = database.CreateDbContext();
    await Should.ThrowAsync<ArgumentException>(() => dbContext.ApplicationUsers
      .Include(u => u.CartItems)
      .SingleAsync(u => u.Id == user.Id, TestContext.Current.CancellationToken));
  }

  private static ApplicationUser NewUser()
  {
    var email = $"reader-{Guid.NewGuid():N}@example.com";
    return new ApplicationUser { UserName = email, Email = email };
  }

  private async Task SaveAsync(ApplicationUser user)
  {
    await using var dbContext = database.CreateDbContext();
    dbContext.ApplicationUsers.Add(user);
    await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
  }
}
