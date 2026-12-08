using Ardalis.GuardClauses;

namespace RiverBooks.Users.Domain;

public class UserStreetAddress
{
  public UserStreetAddress(string userId, Address streetAddress)
  {
    UserId = Guard.Against.NullOrEmpty(userId);
    StreetAddress = Guard.Against.Null(streetAddress);
  }

  // EF Core can't bind a complex property (StreetAddress) through a constructor parameter,
  // so it needs this constructor to materialize the entity.
  private UserStreetAddress() { }

  public Guid Id { get; private set; } = Guid.NewGuid();
  public string UserId { get; private set; } = string.Empty;
  public Address StreetAddress { get; private set; } = default!;
}
