---
title: "Testing Strategy"
description: "Why RiverBooks has automated tests, which kinds it uses, and where to find an example of each"
summary: "The three kinds of tests in RiverBooks, what each one is for, and how they are named"
date: 2026-12-09
weight: 6
---

Automated tests are part of the RiverBooks design, not an optional extra. A modular monolith only stays modular while its rules hold, and its business rules only stay correct while something checks them on every change. The tests do that checking, and they run in CI on every pull request to `main` as part of the solution build.

If a module in this sample has few tests, treat that as a gap still being filled, not as a sign that tests are optional for that kind of code. The [coverage status](#current-gaps) below lists what is still missing.

## Three Kinds of Tests

Each kind answers a different question. Pick the cheapest kind that can actually catch the bug you are worried about.

| Kind | Question it answers | Runs against | Example |
|---|---|---|---|
| Unit tests | Does this rule or handler make the right decision? | Plain objects, with NSubstitute for dependencies | [`RiverBooks.Users.Tests/UseCases`](https://github.com/ardalis/RiverBooks/tree/main/src/RiverBooks.Users.Tests/UseCases) |
| Endpoint (integration) tests | Does the real HTTP request, database, and wiring work end to end? | The whole web app and a real SQL Server in a Docker container | [`RiverBooks.Books.Tests/Endpoints`](https://github.com/ardalis/RiverBooks/tree/main/src/RiverBooks.Books.Tests/Endpoints) |
| Architecture tests | Does the code still respect the module and layer boundaries? | The compiled assemblies | [`RiverBooks.OrderProcessingTests/Arch`](https://github.com/ardalis/RiverBooks/tree/main/src/RiverBooks.OrderProcessingTests/Arch) |

### Unit Tests: Domain Rules and Handlers

Most business logic lives in two places: domain entities and use case handlers. Both are easy to test without a database.

- **Domain entities** are plain classes. Create one, call a method, and check its state. For example, [`ApplicationUser_AddItemToCart_ExistingBook`](https://github.com/ardalis/RiverBooks/blob/main/src/RiverBooks.Users.Tests/Domain/ApplicationUser_AddItemToCart_ExistingBook.cs) proves that adding a book already in the cart merges the quantity and refreshes the price instead of adding a second line.
- **Handlers** depend on interfaces such as a repository or `IMediator`. Replace those with [NSubstitute](https://nsubstitute.github.io/) substitutes so the test controls what they return. For example, [`CheckoutCartHandler_OrderFailed`](https://github.com/ardalis/RiverBooks/blob/main/src/RiverBooks.Users.Tests/UseCases/Cart/Checkout/CheckoutCartHandler_OrderFailed.cs) makes order creation fail and proves the reader's cart is kept and no confirmation email is sent.

These tests run in milliseconds, so write one for every rule that would cost something if it broke. Assertions use [Shouldly](https://docs.shouldly.org/).

### Endpoint Tests: The Real Thing, End to End

Unit tests can't catch a wrong route, a missing DI registration, a broken EF Core mapping, or a migration that doesn't apply. Endpoint tests start the whole application with [FastEndpoints.Testing](https://fast-endpoints.com/docs/integration-unit-testing) and point it at a real SQL Server started by [Testcontainers](https://dotnet.testcontainers.org/). Each test class gets its own throwaway database. See the `Fixture` class next to the tests.

They are slower and need Docker running, so use them for the paths that cross those boundaries rather than for every rule. The same Testcontainers setup also backs the persistence tests in each module's `Data` folder, which check that EF Core can save and load the domain entities.

Not every test in an `Endpoints` folder is an endpoint test in this sense. Some construct the endpoint class directly and substitute `IMediator`, which makes them unit tests of the endpoint's mapping logic. [`BookGetById`](https://github.com/ardalis/RiverBooks/blob/main/src/RiverBooks.Books.Tests/Endpoints/BookGetById.cs) is a short example.

### Architecture Tests: Keeping the Boundaries Honest

Boundaries between modules come from project references, Contracts projects, and `internal` visibility. Layer rules inside each module are enforced at compile time by [NsDepCop]({{< relref "nsdepcop" >}}). Architecture tests cover rules that need to look at the compiled types: [ArchUnitNET](https://github.com/TNG/ArchUnitNET) checks that domain types don't reference infrastructure, and a reflection test checks that a module exposes nothing publicly except its service registration. See [`RiverBooks.OrderProcessingTests/Arch`](https://github.com/ardalis/RiverBooks/tree/main/src/RiverBooks.OrderProcessingTests/Arch) and the [layers]({{< relref "layers" >}}) page for the rules themselves.

## Naming and Layout

- **One test project per module**, in the module's solution folder (for example `RiverBooks.Users.Tests`; `RiverBooks.OrderProcessingTests` predates the dotted name). A module grants its test project access to `internal` members with `InternalsVisibleTo` in its `AssemblyInfo.cs`.
- **Folders mirror the source project.** Tests for `UseCases/Cart/Checkout/CheckoutCartHandler.cs` live in `UseCases/Cart/Checkout/`.
- **Class name: `Subject_Scenario`.** The scenario describes the situation, not the result: `CheckoutCartHandler_OrderCreated`, `CheckoutCartHandler_OrderFailed`, `CheckoutCartHandler_UnknownUser`. When the subject has several methods worth testing, include the method: `ApplicationUser_AddItemToCart_ExistingBook`. One class per scenario keeps each file short and makes the scenario list read like a specification.
- **Method name: `ExpectedOutcome_WhenCondition`**, with an `Async` suffix for async tests: `LeavesCartIntactAndUnsaved_WhenCreateOrderFailsAsync`.
- **Arrange, Act, Assert** inside each unit test, with no shared setup methods. Small `file`-scoped helper classes build test data. Endpoint and persistence tests are the exception: they share an xUnit fixture so the database container starts once per class.

## A Test Must Be Able to Fail

A test that still passes when the code under test is broken is worse than no test, because it gives false confidence. Before you call a test done, delete or invert the line it is meant to protect and confirm the test fails. The repo's `/add-coverage` Claude Code command automates this with mutation testing.

## Current Gaps

Coverage is uneven, and these gaps are not a recommendation:

| Module | Status |
|---|---|
| Books | Endpoints, an entity test, integration query handlers |
| OrderProcessing | `Order.Factory`, query handlers, `CreateOrderCommandHandler`, endpoint classes (unit level), persistence, Redis cache, architecture tests. **Missing:** the domain and integration event handlers |
| SharedKernel | Mediator pipeline behaviors |
| Users | Cart and address domain rules, add-to-cart and checkout handlers, the add-to-cart endpoint, persistence. **Missing:** user creation, the address and cart-listing use cases, and the integration query and event handlers |
| Reporting | `NewOrderCreatedIngestionHandler` (unit level, with `IOrderIngestionService` substituted). **Missing:** the Dapper SQL in `OrderIngestionService`, the report services, and the report endpoints |
| EmailSending | The outbox round trip against a real MongoDB (Testcontainers): `SendEmailCommandHandler`, `MongoDbEmailOutboxProcessor` (send, failure and retry), and the `ListEmails` endpoint. **Missing:** `MimeKitEmailSender` (SMTP) and the background service loop |
