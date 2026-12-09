# Issue #65 — Test Order.Factory and CreateOrderCommandHandler (and fix the swapped order addresses)

- Issue: https://github.com/ardalis/RiverBooks/issues/65
- Parent: #49 (closed) — step 3, first follow-up

## Assumptions

- An address id the cache cannot resolve returns `Result.NotFound` with a message naming
  which address (shipping or billing) and its id. The cache is read-through and already
  reports a miss as `NotFound`, so `NotFound` is the honest status; `Invalid` would imply
  the request was malformed. Any other failed status from the cache is passed through
  unchanged (via `Result.Map`) instead of being re-labelled.
- When an address lookup fails the handler returns before building or saving an order.
- Shipping is looked up before billing (matching the command's parameter order); the
  handler stops at the first failure.

## Phase 1 — Order.Factory tests

- [x] `src/RiverBooks.OrderProcessingTests/Domain/OrderFactory_Create.cs`
  - [x] throws `ArgumentException` (param `orderItems`) for an empty item list
  - [x] copies user id, shipping address, billing address (distinct values) and items
  - [x] raises exactly one `OrderCreatedEvent` whose `Order` is the new order

## Phase 2 — CreateOrderCommandHandler tests + fixes

- [x] Test (written first, fails against current code): the saved order's
      `ShippingAddress` / `BillingAddress` match the command's shipping / billing ids
- [x] Fix the swapped arguments in `CreateOrderCommandHandler`
- [x] Success path: adds and saves the order, returns its id
- [x] Unknown shipping address / unknown billing address → `NotFound`, nothing added or saved
- [x] Implement the `IsSuccess` checks in the handler

## Phase 3 — Docs

- [x] Update "Current Gaps" in `docs/content/docs/architecture/testing.md`

## Automated test requirements

Unit tests only, in `RiverBooks.OrderProcessingTests` (xUnit v3, NSubstitute, Shouldly),
following `docs/content/docs/architecture/testing.md`. No integration tests are needed:
the handler's collaborators are interfaces, and persistence is already covered.

## Phase 4 — Independent review

- [x] Review of the full diff by a separate agent with fresh context
- [x] Address all significant findings (or record why skipped)

## Phase 5 — Verification

- [x] `dotnet build && dotnet test && dotnet format --verify-no-changes` passes

## Review outcome

Separate review agent found no blockers. Findings:

1. **Checkout endpoint returns 200 for any non-Unauthorized failure**
   (`src/RiverBooks.Users/CartEndpoints/Checkout.cs`). **Skipped here, follow-up.**
   This was already true before this change (for example, when order creation failed), and the
   fix belongs to the Users module's endpoint, not to this OrderProcessing issue. Before this
   change an unknown address id caused a 500 from a null dereference. Now the client gets a 200,
   no order is created, and the cart is left as it was.
2. **Pass-through branch tested for shipping only.** Fixed. It is now a `[Theory]` over both
   lookups, and the reason for the `Map` placeholder is commented.
3. **Error test sat in the `_UnknownAddress` class.** Fixed. Moved to
   `CreateOrderCommandHandler_AddressLookupError`.
4. **Address ids aren't checked against the ordering user.** Pre-existing, so it is a follow-up
   and not part of this PR.

## Verification

`dotnet build src/RiverBooks.slnx`, `dotnet test`, `dotnet format --verify-no-changes`, and
slopwatch all pass: 93 tests, 0 warnings. The swap test failed before the fix and passes after it.
