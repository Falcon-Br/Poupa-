# Stabilization database fixture

`stabilization-snapshot.sql` is synthetic and contains no production data or reusable credential. It represents two isolated users, one household, categories, income/expenses across two months, a goal, predictable income and pending/failed sync states.

Expected restore invariants:

| Invariant | Expected |
| --- | ---: |
| Users | 2 |
| Categories | 3 |
| Transactions | 4 |
| Transaction amount sum | 9,725.50 |
| Alpha transactions | 3 |
| Beta transactions | 1 |
| Sync queue rows | 2 |

The integration suite restores this fixture only into a disposable Testcontainers PostgreSQL instance after applying the current schema. Future backfill migrations must preserve these counts and the per-user partition unless a migration explicitly documents a deterministic transformation.
