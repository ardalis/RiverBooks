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

- [ ] Remove the private parameterless constructor from `CartItem`
- [ ] Remove the private parameterless constructor from `OrderItem`
- [ ] Keep `UserStreetAddress`'s, replacing `// EF` with the real reason (EF can't bind a complex property through a constructor)

## Phase 2: Move `[NotMapped]` out of the domain

- [ ] `Order`: drop `[NotMapped]` and the `DataAnnotations.Schema` using; add `builder.Ignore(x => x.DomainEvents)` to `OrderConfiguration`
- [ ] `ApplicationUser`: drop `[NotMapped]`, the `DataAnnotations.Schema` using, and the unused `RiverBooks.Users.Interfaces` using
- [ ] Add `Users/Data/ApplicationUserConfiguration.cs` with `builder.Ignore(x => x.DomainEvents)`
- [ ] `dotnet ef migrations has-pending-model-changes` reports no changes for `UsersDbContext` and `OrderProcessingDbContext`

## Phase 3: Automated tests (integration, real SQL Server)

- [ ] `RiverBooks.Users.Tests/Data`: save an `ApplicationUser` with a `CartItem` and an address, reload in a fresh context; `CartItem` fields (incl. `Id`) round-trip and `UserStreetAddress` loads
- [ ] `RiverBooks.OrderProcessingTests/Data`: save an `Order` (via `Order.Factory`) with an `OrderItem`, reload in a fresh context with items; fields (incl. `Id`) round-trip
- [ ] Add `Testcontainers.MsSql` to `RiverBooks.OrderProcessingTests`

## Phase 4: Independent review

- [ ] Review of the full diff by a separate agent with fresh context (correctness, coverage, security, performance, accessibility)
- [ ] Address all significant findings (or record why not)

## Phase 5: Final verification

- [ ] `dotnet build && dotnet test && dotnet format --verify-no-changes` runs clean
