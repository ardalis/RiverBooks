using RiverBooks.SharedKernel;
using RiverBooks.Users.Domain;

namespace RiverBooks.Users.Tests.Domain;

// Address is a record, so an address with the same values counts as the same address even
// when it is a different instance.
public class ApplicationUser_AddAddress_ExistingAddress
{
  [Fact]
  public void ReturnsExistingAddress_WhenSameAddressIsAddedAgain()
  {
    // Arrange
    var user = new ApplicationUser();
    var original = user.AddAddress(AddressFixtures.Make());

    // Act
    var result = user.AddAddress(AddressFixtures.Make());

    // Assert
    result.ShouldBeSameAs(original);
    user.Addresses.ShouldHaveSingleItem();
  }

  [Fact]
  public void RaisesNoEvent_WhenSameAddressIsAddedAgain()
  {
    // Arrange
    var user = new ApplicationUser();
    user.AddAddress(AddressFixtures.Make());
    ((IHaveDomainEvents)user).ClearDomainEvents();

    // Act
    user.AddAddress(AddressFixtures.Make());

    // Assert
    user.DomainEvents.ShouldBeEmpty();
  }
}

file static class AddressFixtures
{
  public static Address Make() =>
    new("123 Main St", "", "Riverside", "OH", "43210", "USA");
}
