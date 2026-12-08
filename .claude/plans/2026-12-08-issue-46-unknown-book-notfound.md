# Issue #46: Unknown book IDs throw NullReferenceException instead of returning NotFound

- Issue: https://github.com/ardalis/RiverBooks/issues/46
- Parent: #2 (Reader Feedback). Must ship before #47.
- Branch: `fix/46-unknown-book-notfound`

## Assumptions

- #49 (Users test project) is still open, so this PR adds a minimal `RiverBooks.Users.Tests`
  project as the issue directs. #49 can extend it later.
- The owner's comment asks for integration tests for these cases. Every "Done when" item
  gets an integration test that runs the real app against a SQL Server Testcontainer.
  `AddItemToCartHandler` also gets fast unit tests (NSubstitute).
- `DeleteBookAsync` and `NewOrderCreatedIngestionHandler` stay unchanged, per the issue.

## Phase 1: Books service returns null for unknown books

- [x] `IBookService.GetBookByIdAsync` returns `Task<BookDto?>`; `BookService` returns null when missing
- [x] `IBookService.UpdateBookPriceAsync` returns `Task<BookDto?>` (updated book or null)
- [x] `UpdatePrice` endpoint sends 404 on null and drops the second lookup
- [x] `GetById` and `BookDetailsQueryHandler` null checks now work without changes (verify they compile cleanly)

## Phase 2: Users cart handles NotFound

- [x] `AddItemToCartHandler` returns `Result.NotFound()` when the book lookup fails (and drops the `user!`)
- [x] `AddItem` endpoint: early returns after each response; 404 for NotFound; Invalid through `ToMinimalApiResult`

## Phase 3: Automated tests

- [x] `RiverBooks.Books.Tests/Endpoints/BookGetById`: unknown ID returns 404
- [x] `RiverBooks.Books.Tests/Endpoints/BookUpdatePrice`: unknown ID returns 404; known ID returns the updated price
- [x] `RiverBooks.Books.Tests/Integrations/BookDetailsQueryHandler_ThroughMediator`: unknown ID returns `ResultStatus.NotFound` through the real Mediator pipeline
- [x] New `RiverBooks.Users.Tests` (xUnit v3, Shouldly, NSubstitute, FastEndpoints.Testing, Testcontainers), added to the `/Users Module/` folder of `RiverBooks.slnx`; `InternalsVisibleTo` on Users
  - [x] Integration: `POST /cart` with an unknown book returns 404 and `GET /cart` stays empty
  - [x] Integration: `POST /cart` with a known book returns 200 and the cart contains it (guards the happy path after the endpoint rewrite)
  - [x] Unit: `AddItemToCartHandler` returns NotFound for an unknown book without saving; Unauthorized for an unknown user

## Phase 4: Independent review

- [x] Review of the full diff by a separate agent with fresh context
- [x] Address all significant findings (or record why skipped)

## Phase 5: Verification

- [x] `dotnet build` and `dotnet test` pass after the last change (46 tests, run from `src/`). Format: see note.
  - Full `dotnet format --verify-no-changes` exits non-zero on 61 files that already failed before this branch (OrderProcessingTests async naming, migrations whitespace, CHARSET in existing files, and others). None of them are touched here. `dotnet format --verify-no-changes --include <changed files>` is clean.

## Review outcome

Separate-agent review: no high or medium findings. Low findings:

1. Users fixture resolves Books' internal `BookDbContext` by reflection. **Kept, deliberately**: the alternative is `InternalsVisibleTo` from Books to a Users test project, which leaks one module's internals into another. Connection strings go in as configuration, the way the app gets them. The reflection lookup uses `throwOnError: true`, so a rename fails loudly.
2. `SSH.NET` in the Users test csproj. **Kept**: Books.Tests added it in 0938f18 ("fixing SSH.NET reference error") for Testcontainers, and the same setup applies here.
3. The UpdatePrice known-ID test didn't prove the price persisted. **Fixed**: it now reads the book back with `GET /books/{id}`.
4. The class name `BookDetailsQuery_UnknownBook` was misleading. **Fixed**: renamed to `BookDetailsQueryHandler_ThroughMediator`.
5. There was no handler success-path unit test. **Fixed**: added `AddItemToCartHandler_KnownBook`.
6. There is no test for `NewOrderCreatedIngestionHandler`. **Skipped**: the issue says it needs no change, and #49 plans a Reporting test project for it.
7. The GetById `SendAsync` doesn't pass the cancellation token. **Skipped**: the issue says GetById needs no change; it's a nit.
8. AddItem now returns non-OK statuses through `ToMinimalApiResult` instead of 200. **Intended**; noted in the PR.
9. `HttpClient` isn't disposed in a test. **Skipped**: style nit only.
