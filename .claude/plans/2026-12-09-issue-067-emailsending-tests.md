# Issue #67 — Add RiverBooks.EmailSending.Tests with Testcontainers MongoDB

- Issue: https://github.com/ardalis/RiverBooks/issues/67
- Parent: #49 (closed) — step 3, last follow-up

## Design decision

Run the tests against a real MongoDB started by `Testcontainers.MongoDb` (4.16.0, same as
`Testcontainers.MsSql`). One container per test class (`IClassFixture`); each test gets its
own uniquely named collection, so tests don't see each other's emails. `ISendEmail` is
substituted with NSubstitute; logging is asserted with `FakeLogger<T>`.

## Assumptions

- `ISendEmail` and `MongoDbEmailOutboxProcessor` are internal, so `RiverBooks.EmailSending`
  gets an `AssemblyInfo.cs` with `InternalsVisibleTo` for the test project and
  `DynamicProxyGenAssembly2` (NSubstitute), matching the Users and Books modules.
- The image is pinned (`mongo:7.0.14`, matching the devcontainer's `mongo:7`), like the Redis fixture pins its image.
- The `ListEmails` endpoint is covered at unit level with FastEndpoints' `Factory.Create`
  against the container collection, since that's cheap.

## Phase 1 — Test project

- [x] `src/RiverBooks.EmailSending.Tests` (xUnit v3, NSubstitute, Shouldly, coverlet,
      `Microsoft.Extensions.Diagnostics.Testing`, `Testcontainers.MongoDb` 4.16.0)
- [x] Added to `/EmailSending Module/` in `src/RiverBooks.slnx` (CI runs the solution)
- [x] `InternalsVisibleTo` in `RiverBooks.EmailSending`

## Phase 2 — Tests

- [x] `MongoDbFixture` (container + per-test collection helper)
- [x] `SendEmailCommandHandler_Handle`: stores an `EmailOutboxEntity` with all fields,
      unprocessed, and returns its id
- [x] `MongoDbEmailOutboxProcessor_CheckForEmailsToSend`:
  - sends an unprocessed email via `ISendEmail` and marks it processed
  - when sending throws, logs an error and leaves it unprocessed
  - skips already-processed emails
- [x] `List` endpoint returns queued emails and the count

## Phase 3 — Docs

- [x] Update "Current Gaps" in `docs/content/docs/architecture/testing.md`

## Automated test requirements

Integration tests against a real MongoDB container, in `RiverBooks.EmailSending.Tests`.
`MimeKitEmailSender` (SMTP) and the background service loop are out of scope.

## Phase 4 — Independent review

- [x] Review of the full diff by a separate agent with fresh context
- [x] Address all significant findings (or record why skipped)

## Phase 5 — Verification

- [x] `dotnet build && dotnet test && dotnet format --verify-no-changes` passes

## Bug found by the tests

Every outbox insert threw `GuidSerializer cannot serialize a Guid when GuidRepresentation is
Unspecified`: MongoDB.Driver 3.x has no default Guid representation. Fixed with
`[BsonGuidRepresentation(GuidRepresentation.Standard)]` on `EmailOutboxEntity.Id`.

## Review outcome

A separate review agent tried 8 mutations of the production code; the tests caught 6.
Findings:

1. **4 test files lacked the UTF-8 BOM** (format check would fail in CI). Fixed with
   `dotnet format whitespace`.
2. **The processed timestamp only had a lower bound.** Fixed: it must fall between the times
   taken before and after the call.
3. **The list test couldn't tell whether `Count` is computed** (2 rows, `Count == 2`).
   Fixed: it now uses 3 rows.
4. **Old documents written by driver 2.x used the legacy Guid format** and won't match the
   Standard format. Not changed: Standard is the right choice, and no rows were written since
   the 3.x upgrade (every insert threw). Noted in the PR; dropping the dev `mongo-data`
   volume or the collection clears any old rows.
5. **The image version differed from the devcontainer.** Fixed: pinned to `mongo:7.0.14`.
6. **The fixture's `MongoClient` was never disposed.** Fixed.

## Verification

Build (0 warnings, 0 errors), all 102 tests, and `dotnet format --verify-no-changes` pass.
