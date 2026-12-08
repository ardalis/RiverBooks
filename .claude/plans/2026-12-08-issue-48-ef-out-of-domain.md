# Issue #48: Keep EF Core concerns out of domain entities (CartItem, OrderItem, NotMapped)

- Issue: https://github.com/ardalis/RiverBooks/issues/48
- Parent: #2 (Reader Feedback). Related: #50 (layering docs will mention `ApplicationUser : IdentityUser`).
- Branch: `refactor/48-ef-out-of-domain`

## Assumptions

- Accept the behavior change the issue calls out: with constructor binding, `CartItem` / `OrderItem`
  guard clauses run on every load, so a row with an empty `Description` (possible for cart rows that
  predate the `CartItemDescription` migration) now throws on load. Called out in the PR.
- `ApplicationUser : IdentityUser` stays as is (deliberate trade-off, per the issue).
- Persistence tests run against a real SQL Server via Testcontainers (Docker), matching the existing
  endpoint tests. They build the module's `DbContext` directly with a null dispatcher rather than the
  whole web host, since the point is EF materialization, not HTTP.

## Phase 1: Remove EF-only constructors

- [x] Remove the private parameterless constructor from `CartItem`
- [x] Remove the private parameterless constructor from `OrderItem`
- [x] Keep `UserStreetAddress`'s, replacing `// EF` with the real reason (EF can't bind a complex property through a constructor)

## Phase 2: Move `[NotMapped]` out of the domain

- [x] `Order`: drop `[NotMapped]` and the `DataAnnotations.Schema` using; add `builder.Ignore(x => x.DomainEvents)` to `OrderConfiguration`
- [x] `ApplicationUser`: drop `[NotMapped]`, the `DataAnnotations.Schema` using, and the unused `RiverBooks.Users.Interfaces` using
- [x] Add `Users/Data/ApplicationUserConfiguration.cs` with `builder.Ignore(x => x.DomainEvents)`
- [x] Confirm no schema change for `UsersDbContext` and `OrderProcessingDbContext`
  - `dotnet ef migrations add` probes (deleted afterward) show one pending change in each context,
    and it is **pre-existing on `main`**: `CartItemConfiguration` / `OrderItemConfiguration` set
    `Description` to `HasMaxLength(100)` but the migrations left it `nvarchar(max)`. This change adds
    no other differences. Fixing that drift needs a migration (a schema change), which is out of
    scope here; noted in the PR as a follow-up. For the same reason, no automated
    `HasPendingModelChanges()` test was added (it would fail on `main` today).

## Phase 3: Automated tests (integration, real SQL Server)

- [x] `RiverBooks.Users.Tests/Data`: save an `ApplicationUser` with a `CartItem` and an address, reload in a fresh context; `CartItem` fields (incl. `Id`) round-trip and `UserStreetAddress` loads
- [x] Pin the accepted behavior change: a stored cart row with `Description = ''` throws `ArgumentException` on load
- [x] `RiverBooks.OrderProcessingTests/Data`: save an `Order` (via `Order.Factory`) with an `OrderItem`, reload through `EfOrderRepository` + `OrderByIdForUserSpec`; fields (incl. `Id`, `DateCreated`) round-trip
- [x] Add `Testcontainers.MsSql` to `RiverBooks.OrderProcessingTests`

## Phase 4: Independent review

- [x] Review of the full diff by a separate agent with fresh context (correctness, coverage, security, performance, accessibility)
- [x] Address all significant findings (or record why not)
  - No significant findings. Minor/nit findings:
    - Fixtures retried every `SqlException` and skipped the wait-for-server step: **fixed** (copied `IsRetriable` and `WaitForSqlServerAsync` from the endpoint fixture)
    - No test pinned the guard-on-load behavior change: **fixed** (empty-description test)
    - Order test bypassed the app's spec path and skipped `DateCreated`: **fixed**
    - Plan checkboxes unticked: **fixed**
    - `OrderProcessingTests` now needs Docker: **not changed**; CI already runs container tests (Books, Users). Called out in the PR.
    - Whitespace edits in `Order.cs` from `dotnet format`: **kept**; CI's format job (fix mode, changed files) would apply them anyway.
    - Three copies of the container fixture: **not changed**; a shared test utility project is a larger refactor than this issue.

## Phase 5: Final verification

- [x] `dotnet build && dotnet test && dotnet format --verify-no-changes` runs clean
