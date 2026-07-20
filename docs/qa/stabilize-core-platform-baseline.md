# Stabilize Core Platform — Baseline

Captured on 2026-07-15 before application-code changes for `stabilize-core-platform`.

## Toolchain

| Tool | Version |
| --- | --- |
| Node.js | 24.14.0 |
| npm | 11.12.1 |
| .NET SDK | 10.0.100 |
| Docker | 29.2.1 |
| Docker Compose | 5.1.0 |

## Quality commands

| Area | Command | Result |
| --- | --- | --- |
| Front-end lint | `npm run lint` | PASS |
| Front-end typecheck | `npm run typecheck` | PASS |
| Front-end tests | `npm test -- --run` | PASS — 12 files, 46 tests |
| Front-end build | `npm run build` | PASS — 3,103 modules transformed |
| Back-end build | `dotnet build PoupaPlus.slnx -m:1 -v:minimal` | PASS — 0 warnings, 0 errors |
| Back-end tests | `dotnet test PoupaPlus.slnx -m:1 -v:minimal --no-build` | PASS — 6 tests |
| npm audit | `npm audit --json` | PASS — 0 vulnerabilities across 537 dependencies |
| NuGet audit | `dotnet list <project> package --vulnerable --include-transitive` | FAIL — `Microsoft.OpenApi` 2.0.0, High, GHSA-v5pm-xwqc-g5wc in `PoupaPlus.Api` |
| Local services | `docker compose -f docker-compose.yml -f docker-compose.local.yml ps` | No running services |

## Baseline observations

- The production bundle is 861.47 kB JavaScript (240.76 kB gzip) and Vite reports a chunk-size warning.
- The generated PWA precache contains 32 entries totaling approximately 1.76 MiB, including public prototype assets in the current source tree.
- The back-end has only six domain tests and no PostgreSQL integration harness.
- The front-end has 46 tests but does not cover all identified sync, timezone, ordering and failure-state regressions.
- NuGet vulnerability lookup required network access; the result confirms the previously identified high-severity transitive advisory.

## Reproduction notes

- Front-end commands run from `frontend/`.
- Back-end commands run from `backend/`.
- Dependency audits are expected to require registry/network access.
- Docker Desktop was reachable, but the local Poupa+ services were stopped at capture time.
