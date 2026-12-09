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
  for the connection's database and deletes in batches. Neither command needs admin mode.

## Phase 1: Prefixed keys and targeted flush

- [ ] `RedisOrderAddressCache`: single `KeyFor(Guid)` helper with the prefix, used by `GetByIdAsync` and `StoreAsync`
- [ ] `FlushAsync`: `SCAN` for `prefix*` on each connected primary, `DEL` in batches, log the count
- [ ] Update `IOrderAddressCache.FlushAsync` XML docs

## Phase 2: Automated tests (integration, real Redis via Testcontainers, `RiverBooks.OrderProcessingTests/Infrastructure`)

- [ ] Add `Testcontainers.Redis` to `RiverBooks.OrderProcessingTests`
- [ ] Connect **without** `allowAdmin` (the bug's precondition)
- [ ] Store/Get round-trips, and the value is stored under the prefixed key
- [ ] Flush removes every cached address (more than one SCAN page) and leaves unrelated keys intact
- [ ] Flush through `ReadThroughOrderAddressCache` (the registered `IOrderAddressCache`) also works
- [ ] Remove the old substitute test that pinned `FLUSHDB`
- [ ] Manual: run the Web host in Development against a Redis container; `POST /flushcache` returns 200

## Phase 3: Docs

- [ ] `layers.md`: the worked example's "after" code and wording reflect the targeted flush

## Phase 4: Independent review

- [ ] Separate agent (fresh context) reviews the diff: correctness, missed requirements, test gaps, security, performance, accessibility
- [ ] Address all significant findings (or record why not, below)

## Phase 5: Verification

- [ ] `dotnet build && dotnet test && dotnet format --verify-no-changes` runs clean
