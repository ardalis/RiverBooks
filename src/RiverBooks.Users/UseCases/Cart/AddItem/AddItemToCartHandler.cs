using Ardalis.Result;
using Mediator;
using RiverBooks.Books.Contracts;
using RiverBooks.Users.Domain;
using RiverBooks.Users.Interfaces;

namespace RiverBooks.Users.UseCases.Cart.AddItem;

public class AddItemToCartHandler : IRequestHandler<AddItemToCartCommand, Result>
{
  private readonly IApplicationUserRepository _userRepository;
  private readonly IMediator _mediator;

  public AddItemToCartHandler(IApplicationUserRepository userRepository,
    IMediator mediator)
  {
    _userRepository = userRepository;
    _mediator = mediator;
  }

  public async ValueTask<Result> Handle(AddItemToCartCommand request, CancellationToken cancellationToken)
  {
    var user = await _userRepository.GetUserWithCartByEmailAsync(request.EmailAddress);

    if (user is null)
    {
      return Result.Unauthorized();
    }

    var bookDetailsQuery = new BookDetailsQuery(request.BookId);
    var result = await _mediator.Send(bookDetailsQuery, cancellationToken);

    if (result.Status == ResultStatus.NotFound)
    {
      return Result.NotFound();
    }

    if (!result.IsSuccess)
    {
      return Result.Error(new ErrorList(result.Errors));
    }

    var bookDetails = result.Value;

    var newCartItem = new CartItem(request.BookId, request.Quantity, bookDetails.Price, $"{bookDetails.Title} by {bookDetails.Author}");

    user.AddItemToCart(newCartItem);

    await _userRepository.SaveChangesAsync();

    return Result.Success();
  }

}
