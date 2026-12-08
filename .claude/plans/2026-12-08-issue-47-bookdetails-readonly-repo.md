# Issue #47: BookDetailsQueryHandler reads through IReadOnlyBookRepository instead of IBookService

- Issue: https://github.com/ardalis/RiverBooks/issues/47
- Parent: #2 (Reader Feedback). Depends on #46 (merged in #58).
- Branch: `refactor/47-bookdetails-readonly-repo`

## Assumptions

- The existing `BookDetailsQueryHandler_ThroughMediator` integration tests (added in #58) already
  cover known and unknown IDs through the real host. This PR keeps them and adds fast unit tests
  that construct the handler directly with an NSubstitute `IReadOnlyBookRepository`, following
  the repo's test-authoring skill (NSubstitute added to `RiverBooks.Books.Tests`;
  `InternalsVisibleTo("DynamicProxyGenAssembly2")` added to Books, as OrderProcessing does).
- The Web host guard limits the `RiverBooks.Books` root namespace to `BookModuleServiceExtensions`,
  mirroring the OrderProcessing guard. `RiverBooks.Books.Contracts` stays available.
- Users handlers and `IBookService` endpoints stay unchanged, per the issue.

## Phase 1: Handler reads through the read-only repository

- [x] Register `IReadOnlyBookRepository` by forwarding to the scoped `IBookRepository`
- [x] `BookDetailsQueryHandler` becomes `internal`, depends on `IReadOnlyBookRepository`, maps `Book` straight to `BookDetailsResponse`
- [x] `Books/AssemblyInfo.cs`: `InternalsVisibleTo("RiverBooks.Web")` (Mediator source generator)

## Phase 2: Web host guard for Books

- [x] Add a Books block to `RiverBooks.Web/config.nsdepcop` (`VisibleMembers` + `Disallowed` for `BookEndpoints`, `Data`, `Integrations`)
- [x] Update `docs/content/docs/architecture/nsdepcop.md` (rules table, host guard section)
- [x] Confirm the guard: temporarily add a violating reference in Web, build fails with NSDEPCOP01, remove it
  - Probe referenced `Integrations.BookDetailsQueryHandler`, `Data.BookDbContext`, `BookEndpoints.GetById`,
    `IReadOnlyBookRepository` (all four failed with NSDEPCOP01), plus `BookModuleServiceExtensions` and
    `Contracts.BookDetailsQuery` (both allowed). Probe deleted afterward.

## Phase 3: Automated tests

- [x] Unit (`RiverBooks.Books.Tests/Integrations`): `BookDetailsQueryHandler_KnownBook` returns details; `BookDetailsQueryHandler_UnknownBook` returns NotFound (NSubstitute)
- [x] Integration (existing `BookDetailsQueryHandler_ThroughMediator`): still passes through the real Mediator pipeline

## Phase 4: Independent review

- [x] Review of the full diff by a separate agent with fresh context (no significant findings)
- [x] Addressed: switched hand-rolled fake to NSubstitute; one test class per outcome; CRLF line endings on the handler
- [x] Addressed: recorded exact guard probe results (above)
- Skipped (nit): rewording the OrderProcessing-specific intro of the host guard docs section; the new Books paragraph covers it
- Deferred (nit, out of scope): `EfBookRepository.GetByIdAsync` uses tracked `FindAsync`; an `AsNoTracking` read path could follow later

## Phase 5: Verification

- [x] `dotnet build`: 0 warnings, 0 errors
- [x] `dotnet test`: 48 passed, 0 failed (Books 13, Users 6, OrderProcessing 26, SharedKernel 3)
- [ ] `dotnet format --verify-no-changes`: exits 2, but the same check fails on `main` (pre-existing IDE1006/whitespace
  issues across many projects). None of the files changed here are reported.
