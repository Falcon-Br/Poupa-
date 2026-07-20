# Poupa+

Poupa+ is a personal finance MVP focused on offline-first usage, API synchronization, and simple organization of goals, transactions, categories, and household groups.

![Dashboard](./frontend/public/stitch/main-dashboard.png)

## About the project

Poupa+ combines a React web interface with a .NET API and PostgreSQL persistence. The application is organized to work well both in local development and in a fully containerized setup, which makes MVP demos, validation, and onboarding much easier.

### Current core capabilities

- Local user registration and login
- Transaction creation and listing
- Categories, goals, and predictable incomes
- Household groups and basic sharing
- API synchronization
- PWA structure with IndexedDB for offline-first support

## Technologies

These are the main technologies used in the project:

- Frontend: React 18, TypeScript, Vite, and PWA
- Backend: .NET 10 Minimal API
- Database: PostgreSQL 17
- Local persistence: IndexedDB with Dexie
- Charts: Recharts
- Containers: Docker and Docker Compose
- Testing: Vitest and xUnit

## Stack services

- `frontend`: web application served by Nginx
- `api`: .NET API for authentication, synchronization, and finance domain logic
- `migrate`: one-shot runner that applies the ordered, checksummed SQL migrations
- `db`: PostgreSQL database; the API runtime only starts after the required schema version is present

## Running with Docker

Dependencies:

- Docker Desktop
- Docker Compose

To build and start the full stack locally with host ports published:

```powershell
docker compose -f docker-compose.yml -f docker-compose.local.yml up -d --build
```

The base `docker-compose.yml` intentionally does not publish host ports, which avoids port collisions in Coolify/production.

Local endpoints:

- Frontend: `http://localhost:8080`
- API health: `http://localhost:5254/api/health`
- PostgreSQL: `localhost:5432` when using `docker-compose.local.yml`

To follow logs:

```powershell
docker compose logs -f
```

To stop the containers:

```powershell
docker compose down
```

## Running locally without Docker

### Database

For local API development with `dotnet run`, publish PostgreSQL on the host port:

```powershell
docker compose -f docker-compose.yml -f docker-compose.local.yml up -d db
```

### Backend

```powershell
dotnet test backend/PoupaPlus.slnx
dotnet run --project backend/PoupaPlus.Api/PoupaPlus.Api.csproj
```

### Frontend

```powershell
cd frontend
npm install
npm run dev
```

## Quality

Main project checks:

```powershell
cd frontend
npm run lint
npm test -- --run
npm run build

cd ..\backend
dotnet test PoupaPlus.slnx
dotnet build PoupaPlus.Api\PoupaPlus.Api.csproj
```

## MVP screens

### Dashboard

![Main dashboard](./frontend/public/stitch/main-dashboard.png)

### Transactions

![Transactions screen](./frontend/public/stitch/transactions-screen-latest.png)

### Goals

![Goals screen](./frontend/public/stitch/goals-screen-latest.png)

### Sharing and household groups

![Sharing screen](./frontend/public/stitch/imports-sharing.png)

## Repository structure

```text
backend/    .NET API, domain, and tests
frontend/   React PWA application
database/   PostgreSQL schema
openspec/   OpenSpec specifications and change proposals
.aiox-core/ AIOX framework, agents, orchestration, and IDE sync assets
```

## Spec-driven development and orchestration

This repository uses both [OpenSpec](https://github.com/Fission-AI/OpenSpec) and [AIOX](https://github.com/SynkraAI/aiox-core).

- OpenSpec owns product specs and change proposals in `openspec/`
- AIOX provides agent personas, orchestration, guardrails, and Codex skill activation through `.aiox-core/` and `.codex/skills/`
- For product changes, start in OpenSpec; for guided execution, activate the relevant AIOX agent

## Links

- Repository: this local project will be published to GitHub as an MVP
- Docker Compose: [`docker-compose.yml`](./docker-compose.yml)
- Versioned migrations: [`backend/PoupaPlus.Infrastructure/Persistence/Migrations/Scripts`](./backend/PoupaPlus.Infrastructure/Persistence/Migrations/Scripts)

## Version

`0.1.1`

## Author

Poupa+ project in MVP stage.
