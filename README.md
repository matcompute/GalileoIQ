# GalileoIQ

GalileoIQ is an AI-assisted document intelligence platform for contracts, invoices, procurement packs, and compliance records. It is designed to help teams search operational knowledge faster, compare revisions with context, surface risk indicators, and answer document questions with grounded citations.

## Core Capabilities

- JWT-authenticated multi-role workspace
- document library with filtering and detail views
- structured field extraction
- risk flagging for renewal, expiry, liability, and jurisdiction patterns
- grounded Q&A with source citations
- version comparison for changed clauses
- local ingest flow for text-based documents

## Architecture

- ASP.NET Core 8 Web API
- Angular 19 frontend
- Entity Framework Core
- SQLite for the local demonstration environment

The current implementation uses deterministic analysis heuristics so the application remains fully runnable on a single machine without external AI dependencies. The architecture is intentionally compatible with a later move to PostgreSQL and vector-based retrieval.

## Demonstration Accounts

All seeded users share the same password:

```text
GalileoIQ123!
```

Accounts:

- `admin@galileoiq.io`
- `ops.manager@galileoiq.io`
- `analyst@galileoiq.io`
- `executive@galileoiq.io`

## Running the Application

From the project root, start the backend:

```powershell
.\scripts\Run-Backend.ps1
```

In a second terminal, start the frontend:

```powershell
.\scripts\Run-Frontend.ps1
```

Application URL:

```text
http://127.0.0.1:4201
```

Health endpoint:

```text
http://127.0.0.1:5060/api/health
```

## Verification

Backend:

```powershell
dotnet test backend\GalileoIQ.sln -m:1
```

Frontend:

```powershell
npm run build --prefix frontend
```


