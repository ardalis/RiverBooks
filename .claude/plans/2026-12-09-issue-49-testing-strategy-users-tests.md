# Issue #49: Document the testing strategy and add tests for the Users module

- Issue: https://github.com/ardalis/RiverBooks/issues/49 (part of #2, Reader Feedback)
- Branch: `test/49-testing-strategy-users-tests`

## Assumptions

- `RiverBooks.Users.Tests`, the Users `InternalsVisibleTo`, and the `AddItemToCartHandler`
  tests (unknown user, unknown book) already shipped with #46. This PR does not redo them.
- Step 3 of the issue (Order.Factory, Reporting, EmailSending tests) is out of scope here.
  The issue's "Done when" allows filing them separately; that is proposed to the user rather
  than done without approval. Initially the PR used `Relates to #49`. After the user asked for the follow-ups to be filed (#65–#67), it switched to `Fixes #49`.
- "Linked from the architecture section" is satisfied by placing the page under
  `docs/content/docs/architecture/` (the section lists its child pages), plus a link from the
  tech stack list on the docs landing page.
- `CheckoutCartHandler` behavior is tested as it is today (the email is sent inline, with the
  TODO to move it to an event handler). Tests assert the observable outcome, so they survive
  that refactor as long as an email is still requested.

## Phase 1: Users domain unit tests (`RiverBooks.Users.Tests/Domain`)

- [x] `ApplicationUser_AddItemToCart_NewBook`: a book not yet in the cart is added as-is
- [x] `ApplicationUser_AddItemToCart_ExistingBook`: quantity is summed, unit price and description refreshed, no second line item
- [x] `ApplicationUser_AddAddress_NewAddress`: returns a new address for the user and raises `AddressAddedEvent` for it
- [x] `ApplicationUser_AddAddress_ExistingAddress`: returns the existing instance, no new address, no event

## Phase 2: Checkout handler unit tests (`RiverBooks.Users.Tests/UseCases/Cart/Checkout`, NSubstitute)

- [x] `CheckoutCartHandler_OrderCreated`: returns the order id, sends `CreateOrderCommand` with the cart items, clears the cart and saves, queues an email to the user
- [x] `CheckoutCartHandler_OrderFailed`: returns the failure status, cart intact, no save, no email
- [x] `CheckoutCartHandler_UnknownUser`: returns Unauthorized, no order command sent

## Phase 3: Docs

- [x] `docs/content/docs/architecture/testing.md`: why each kind of test exists with real examples (handler unit tests, endpoint tests on real SQL Server via Testcontainers, architecture tests), the naming convention, and that the remaining gaps are gaps, not a recommendation
- [x] Link it from the tech stack list in `docs/content/docs/_index.md`
- [x] (review) Link it from the architecture overview's "Explore More" list

## Phase 4: Independent review

- [x] Separate agent (fresh context) reviews the diff
- [x] Address all significant findings (or record why not)

### Review outcome

No significant findings. All minor findings and nits were fixed:

1. Users row in "Current Gaps" read as complete → lists the missing Users use cases and handlers.
2. Page claimed NsDepCop enforces boundaries between modules → it enforces layer rules inside a module; module boundaries come from project references, Contracts, and `internal`.
3. Unit-level endpoint-class tests were conflated with endpoint integration tests → the page now distinguishes them, and the OrderProcessing row lists persistence.
4. The documented naming convention didn't match the `Subject_Method_Scenario` domain test names → the variant is documented.
5. `ClearsCartAndSaves` would pass if the handler saved before clearing → it now asserts the cart is empty *at save time* (renamed `SavesEmptiedCart_WhenOrderIsCreatedAsync`); verified by swapping the two lines in the handler.
6. "No shared setup" was stated for all tests → scoped to unit tests; the shared database fixture is called out.
7. `CheckoutCartHandler_OrderFailed` helpers → `file static class OrderFailedFixture`.
8. `AddsSecondAddress_WhenAnyFieldDiffers` overclaimed → `_WhenOnlyStreet2Differs`.
9. Page not in the overview's "Explore More" list → added.
10. "every pull request" → "every pull request to `main`".
11. `RiverBooks.OrderProcessingTests` naming exception → noted.
12. Mixed heading case → title case throughout.

## Phase 5: Verification

- [x] `dotnet build && dotnet test && dotnet format --verify-no-changes` from `src/` runs clean
- [x] Mutation spot-checks: break `AddItemToCart` merge, `AddAddress` dedupe, and the checkout failure early-return; the new tests fail
  (also: drop the price refresh, drop the `AddressAddedEvent`, drop `ClearCart`, and save before clearing; each fails at least one new test)

## Phase 6: Follow-ups (requested by the user after the PR opened)

- [x] CI: every `Build and Test` run since at least July ended in `startup_failure`, because the reusable test-coverage job requests `pull-requests: write` and `build.yml` granted only `contents: read`. Granted it, so the new tests actually run in CI (an issue requirement).
- [x] Slopwatch: regenerated `.slopwatch/baseline.json` for schema v2 (`slopwatch init --force`). One entry remains (the CA1814 pragma in the Books initial migration); slopwatch 0.5.0 no longer flags the two EmailSending catch-and-log blocks.
- [x] Step 3 follow-ups filed as sub-issues of #49: #65 (Order.Factory and CreateOrderCommandHandler, including a likely swap of shipping and billing addresses), #66 (Reporting tests), #67 (EmailSending tests with MongoDB Testcontainers). With those filed, all of #49's "Done when" items are met, so the PR now says `Fixes #49`.
