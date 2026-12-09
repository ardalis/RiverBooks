# Issue #62: POST /flushcache fails because FLUSHDB requires Redis admin mode

- Issue: https://github.com/ardalis/RiverBooks/issues/62
- Found in: #50 / #61 (merged). Branch: `fix/62-flushcache-own-keys`
- Approach: **option 2**, chosen by the user: delete only the address cache's own keys. Admin mode stays off.

## Assumptions

- Key format becomes `OrderProcessing:OrderAddress:{addressId}` (module + cache name), so the
  keys can be matched with one `SCAN` pattern and can't collide with other Redis users.
- Existing bare-GUID entries from before this change are no longer read and are not deleted by
  `FlushAsync`. They have no TTL, so they stay until Redis is cleared another way. This only
  affects local dev/test Redis instances, and a cache miss just refetches the address. Noted in the PR.
- `FlushAsync` scans every connected primary (`IServer.KeysAsync`, which uses `SCAN`, not `KEYS`)
  for the connection's database and deletes in pipelined single-key `DEL`s (batches of 250).
  Neither command needs admin mode. If no primary is connected it throws instead of reporting success.

## Phase 1: Prefixed keys and targeted flush

- [x] `RedisOrderAddressCache`: single `KeyFor(Guid)` helper with the prefix, used by `GetByIdAsync` and `StoreAsync`
- [x] `FlushAsync`: `SCAN` for `prefix*` on each connected primary, `DEL` in batches, log the count
- [x] (review) Throw `InvalidOperationException` when no primary is connected; single-key `DEL`s so it's cluster-safe
- [x] (review) Fix the stale `FlushCache` endpoint summary
- [x] Update `IOrderAddressCache.FlushAsync` XML docs

## Phase 2: Automated tests (integration, real Redis via Testcontainers, `RiverBooks.OrderProcessingTests/Infrastructure`)

- [x] Add `Testcontainers.Redis` 4.16.0 (matches `Testcontainers.MsSql`); fixture `RedisContainerFixture` pins `redis:7.4.2-alpine`
- [x] Connect **without** `allowAdmin` (the bug's precondition)
- [x] Store/Get round-trips, and the value is stored under the prefixed key
- [x] Flush removes every cached address (600, more than one SCAN page; existence asserted before the flush) and leaves unrelated, bare-GUID and lookalike-prefix keys intact
- [x] Flush through `ReadThroughOrderAddressCache` (the registered `IOrderAddressCache`) also works
- [x] Flush throws when no Redis server is connected
- [x] Remove the old substitute test that pinned `FLUSHDB`
- [x] Mutation checks: reintroducing `FLUSHDB` fails 3 tests with the admin-mode error; matching `*` fails the unrelated-keys test; disabling the no-connection guard fails its test
- [x] Manual: Web host in Development against a Redis container (port 6390, since 6379 was already in use locally): `POST /flushcache` returned 204, deleted the 2 prefixed keys, kept `SomeOtherModule:keep`

## Phase 3: Docs

- [x] `layers.md`: the worked example's "after" code and wording reflect the targeted flush

## Phase 4: Independent review

- [x] Separate agent (fresh context) reviews the diff: correctness, missed requirements, test gaps, security, performance, accessibility
- [x] Address all significant findings (or record why not, below)

### Review outcome

No significant findings. All minor findings and nits were fixed:

1. Flush reported success when Redis was unreachable (`abortConnect=false`) → throws when no primary was scanned; new test.
2. Multi-key `DEL` fails across cluster hash slots → pipelined single-key deletes.
3. Stale `FlushCache` XML summary → reworded.
4. Flush tests could pass if nothing was stored → existence asserted before flushing.
5. Misleading isolation comment → now says the tests rely on serial execution within the class.
6. Test method names → `Outcome_WhenConditionAsync`.
7. Floating image tag, confusing fixture name → `redis:7.4.2-alpine`, `RedisContainerFixture`.
8. Plan said 200 → the endpoint returns 204; plan updated.

## Phase 5: Verification

- [x] `dotnet build && dotnet test && dotnet format --verify-no-changes` runs clean
