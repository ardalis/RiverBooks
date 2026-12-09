using RiverBooks.Users.Domain;

namespace RiverBooks.Users.Tests.Domain;

public class ApplicationUser_AddAddress_NewAddress
{
  [Fact]
  public void ReturnsAddressOwnedByUser_WhenAddressIsNew()
  {
    // Arrange
    var user = new ApplicationUser();
    var address = AddressFixtures.Make();

    // Act
    var result = user.AddAddress(address);

    // Assert
    result.UserId.ShouldBe(user.Id);
    result.StreetAddress.ShouldBe(address);
    user.Addresses.ShouldHaveSingleItem().ShouldBeSameAs(result);
  }

  [Fact]
  public void RaisesAddressAddedEvent_WhenAddressIsNew()
  {
    // Arrange
    var user = new ApplicationUser();

    // Act
    var result = user.AddAddress(AddressFixtures.Make());

    // Assert
    var domainEvent = user.DomainEvents.ShouldHaveSingleItem().ShouldBeOfType<AddressAddedEvent>();
    domainEvent.NewAddress.ShouldBeSameAs(result);
  }

  [Fact]
  public void AddsSecondAddress_WhenOnlyStreet2Differs()
  {
    // Arrange
    var user = new ApplicationUser();
    user.AddAddress(AddressFixtures.Make());

    // Act
    user.AddAddress(AddressFixtures.Make() with { Street2 = "Apt 2" });

    // Assert
    user.Addresses.Count.ShouldBe(2);
    user.DomainEvents.Count().ShouldBe(2);
  }
}

file static class AddressFixtures
{
  public static Address Make() =>
    new("123 Main St", "", "Riverside", "OH", "43210", "USA");
}
