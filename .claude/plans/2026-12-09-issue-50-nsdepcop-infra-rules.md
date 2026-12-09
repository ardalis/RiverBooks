# Issue #50: Enforce infrastructure dependency rules with NsDepCop and document the layers

- Issue: https://github.com/ardalis/RiverBooks/issues/50
- Parent: #2 (Reader Feedback). Related: #48 (`ApplicationUser : IdentityUser` exception).
- Branch: `refactor/50-nsdepcop-infra-rules`

## Assumptions

- "Unavailable outside Development and Testing" is implemented in the endpoint: it injects
  `IHostEnvironment` and returns `404 Not Found` (no flush) unless the environment is `Development`
  or `Testing`. A 404 hides that the route exists, and it keeps the decision inside the module rather
  than adding module-specific filtering to the Web host. It stays `AllowAnonymous` in those
  environments because it's a dev/test convenience used from `RiverBooks.Web.http`.
- `FlushAsync` on `IOrderAddressCache` flushes the whole Redis database (same behavior as today),
  since Redis is only used for this cache in OrderProcessing.
- EmailSending and Reporting stay flat with no driver bans (per the issue); the docs say so.

## Phase 1: NsDepCop rules

- [x] OrderProcessing: ban `StackExchange.Redis.*` and `Microsoft.EntityFrameworkCore.*` from `Endpoints`, `UseCases` and (after review) `Integrations`; ban EF Core from `Domain`
- [x] Users: ban `Data` from `CartEndpoints` and `UserEndpoints`; ban EF Core from `Domain`, `UseCases` and (after review) `Integrations`, `CartEndpoints`, `UserEndpoints`
- [x] Build and confirm `FlushCache.cs` is the only violation (7 `NSDEPCOP01` errors, all in `FlushCache.cs`)

## Phase 2: Fix `FlushCache`

- [x] Add `Task FlushAsync()` to `IOrderAddressCache`
- [x] Implement in `RedisOrderAddressCache` (`FLUSHDB`), delegate from `ReadThroughOrderAddressCache`
- [x] Endpoint depends on `IOrderAddressCache` + `IHostEnvironment`; returns 404 outside Development/Testing and (after review) is excluded from Swagger there
- [x] Build is clean with the new rules

## Phase 3: Automated tests (unit, `RiverBooks.OrderProcessingTests/Endpoints`)

- [x] `FlushCache_Environment`: flushes the cache in Development and in Testing
- [x] Returns 404 and does not flush in Production / Staging
- [x] `ReadThroughOrderAddressCache_FlushesRedis`: `FlushAsync` reaches Redis as `FLUSHDB` (`RiverBooks.OrderProcessingTests/Infrastructure`)
- [x] Mutation check: forcing the environment guard to `true` makes the 404 tests fail
- [x] Confirm each new NsDepCop rule triggers (temporary violating reference, build fails, revert): all 14 rules produced `NSDEPCOP01` for their probe file

## Phase 4: Docs

- [x] Add `docs/content/docs/architecture/layers.md`: folder-to-layer table, the inward rule + composition-root exception, `FlushCache` before/after with the `NSDEPCOP01` error, known exceptions (`ApplicationUser : IdentityUser`, flat modules, `ReachInSqlQuery`)
- [x] Update the rules table in `nsdepcop.md` and link to `layers.md`

## Phase 5: Independent review

- [x] Separate agent (fresh context) reviews the full diff against the issue: correctness, missed requirements, test gaps, security, performance, accessibility
- [x] Address all significant findings (or record why not, below)

### Review outcome

No significant findings. Minor findings and what happened to them:

1. Library bans didn't cover `Integrations` / Users endpoints → **fixed**: added the rules; documented the `UserManager` endpoints as a deliberate exception.
2. `FLUSHDB` described as "clears the address cache" → **fixed**: interface XML doc and `layers.md` now say it flushes the whole Redis database.
3. Endpoint still listed in Swagger in production → **fixed**: `ExcludeFromDescription()` outside Development/Testing. Verified by running the host: in Production the route is absent from `swagger.json` and `POST /flushcache` returns 404.
4. `ShouldNotBe(404)` assertion couldn't fail → **fixed**: asserts 200. **Not done:** an HTTP-level `FastEndpoints.Testing` test. It would need a real Redis (Testcontainers) for the module to start, and the routing/anonymous wiring is unchanged from `main`.
5. Test spans two classes → **fixed** by renaming to `ReadThroughOrderAddressCache_FlushesRedis`.
6. Duplicate warning logs → **fixed**: the endpoint's log and logger were removed; the Redis cache logs the flush.
7, 8. Doc wording (`handlers`, `Interfaces` placement) → **fixed**.

### Found, out of scope

- `POST /flushcache` has never worked against a real Redis: `FLUSHDB` needs `allowAdmin=true` on the connection, and the configured connection string doesn't set it (`RedisCommandException: This operation is not available unless admin mode is enabled`). Behavior is unchanged by this PR. Fixing it means either enabling admin mode for the app's shared connection or deleting only cache keys; that's a separate decision, flagged in the PR.

## Phase 6: Verification

- [x] `dotnet build && dotnet test && dotnet format --verify-no-changes` runs clean
