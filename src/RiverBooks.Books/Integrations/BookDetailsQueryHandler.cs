using Ardalis.Result;
using Mediator;
using RiverBooks.Books.Contracts;

namespace RiverBooks.Books.Integrations;

// Reads straight from the read-only repository: a query needs no write methods, and
// IBookService would only add a Book -> BookDto mapping before this one.
internal class BookDetailsQueryHandler : IRequestHandler<BookDetailsQuery, Result<BookDetailsResponse>>
{
  private readonly IReadOnlyBookRepository _bookRepository;

  public BookDetailsQueryHandler(IReadOnlyBookRepository bookRepository)
  {
    _bookRepository = bookRepository;
  }

  public async ValueTask<Result<BookDetailsResponse>> Handle(BookDetailsQuery request, CancellationToken cancellationToken)
  {
    var book = await _bookRepository.GetByIdAsync(request.BookId);

    if (book is null) { return Result.NotFound(); }

    return new BookDetailsResponse(book.Id, book.Title, book.Author, book.Price);
  }
}
