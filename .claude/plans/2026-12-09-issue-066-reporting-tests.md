# Issue #66 — Add RiverBooks.Reporting.Tests, starting with NewOrderCreatedIngestionHandler

- Issue: https://github.com/ardalis/RiverBooks/issues/66
- Parent: #49 (closed) — step 3, second follow-up

## Design decision

Use the issue's preferred approach: extract `IOrderIngestionService` from the concrete,
Dapper-backed `OrderIngestionService`, register it in `ReportingModuleServicesExtensions`,
and depend on the interface in `NewOrderCreatedIngestionHandler`. The handler tests then
substitute it with NSubstitute. No database is needed for these tests.

## Assumptions

- "Logs a warning" is asserted with `FakeLogger<T>` from
  `Microsoft.Extensions.Diagnostics.Testing`, because NSubstitute can't match
  `ILogger.Log<TState>` calls against the internal `FormattedLogValues` state type.
- The year and month come from `OrderDetails.DateCreated` (the order's date), not from the
  event's own `DateCreated`. The tests use distinct values for the two so a mix-up fails.
- The interface stays public, like the class it replaces; nothing new needs
  `InternalsVisibleTo`.

## Phase 1 — Extract the interface

- [x] Add `IOrderIngestionService` in `Integrations/`
- [x] `OrderIngestionService` implements it
- [x] Register `IOrderIngestionService` → `OrderIngestionService` (scoped)
- [x] Handler depends on `IOrderIngestionService`

## Phase 2 — Test project

- [x] `src/RiverBooks.Reporting.Tests` (xUnit v3, NSubstitute, Shouldly, coverlet), modeled
      on `RiverBooks.Users.Tests`; references `RiverBooks.Reporting` only
- [x] Added to `/Reporting Module/` in `src/RiverBooks.slnx` (so CI runs it via the solution)

## Phase 3 — Handler tests

- [x] `NewOrderCreatedIngestionHandler_BookFound`: records a `BookSale` with the order's
      year/month, author, title, book id, `UnitsSold = Quantity`,
      `TotalSales = Quantity * UnitPrice`; one call per item
- [x] `NewOrderCreatedIngestionHandler_BookLookupFails`: the failed item is skipped with a
      warning, and the items before and after it are still ingested

## Phase 4 — Docs

- [x] Update "Current Gaps" in `docs/content/docs/architecture/testing.md`

## Automated test requirements

Unit tests only, in `RiverBooks.Reporting.Tests`. `OrderIngestionService`'s SQL is not
covered here; a Testcontainers test for it can be a follow-up.

## Phase 5 — Independent review

- [x] Review of the full diff by a separate agent with fresh context
- [x] Address all significant findings (or record why skipped)

## Phase 6 — Verification

- [x] `dotnet build && dotnet test && dotnet format --verify-no-changes` passes

## Review outcome

A separate review agent found no correctness problems and confirmed DI, NsDepCop, and
conventions. Findings:

1. **New test files lacked the UTF-8 BOM** that `.editorconfig` requires. Fixed with
   `dotnet format`.
2. **Multi-item test only checked book ids**, so using the wrong item's quantity or price
   would pass. Fixed: it now checks `UnitsSold` and `TotalSales` for each ingested item.
3. **The month check depended on the run date** (the event's own `DateCreated` is "now").
   Fixed: the order date is derived from "now" so its year and month always differ.
4. **Only `NotFound` was tested as a failure.** Fixed: a `[Theory]` over `NotFound` and
   `Error`, so narrowing the check to `IsNotFound()` would fail.
5. **The cancellation token wasn't forwarded.** Partly fixed: the handler now passes `ct`
   to `BookDetailsQuery`, and the found-book test only matches the caller's token.
   **Skipped:** adding a token to `IOrderIngestionService` would mean changing the Dapper
   calls, which are outside this issue and still untested. That is a follow-up.

## Verification

Build (0 warnings), all 96 tests, `dotnet format --verify-no-changes`, and slopwatch pass.
Mutations of the handler (`continue` → `break`, and `TotalSales = UnitPrice`) each made
the tests fail.
