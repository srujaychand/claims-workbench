# ProtectYou Claims Workbench

A unified workbench for claims adjusters to manage their caseload, review claim details, move claims through their lifecycle, attach documents and communicate with partner repairers.

- **Backend:** ASP.NET Core (.NET 10), EF Core, PostgreSQL 17, ASP.NET Core Identity + JWT (in an HttpOnly cookie)
- **Frontend:** Angular 22 (standalone components, signals, TypeScript strict), Angular Material

## Prerequisites

- .NET 10 SDK
- Node.js 22 or later (developed on 24) and npm
- Docker (for PostgreSQL)

## Run locally

Three terminals, from the repository root.

**1. Database** (PostgreSQL 17 on `localhost:5432`, dev-only credentials in `docker-compose.yml`):

```bash
docker compose up -d
```

**2. API** (http://localhost:5080). In Development it applies migrations and seeds demo data on startup:

```bash
dotnet run --project backend/src/ClaimsWorkbench.Api
```

Check it with http://localhost:5080/health.

**3. Frontend** (http://localhost:4200):

```bash
cd frontend
npm install
npm start
```

Open http://localhost:4200 and sign in with one of the seed accounts below.

The API allows CORS only from `http://localhost:4200`, and the frontend calls the API at `http://localhost:5080/api/v1`. Keep these ports, or change both `Cors:AllowedOrigins` in `appsettings.Development.json` and `API_BASE_URL` in `frontend/src/app/core/api/api-config.ts`.

### Try it

- **As an adjuster** (e.g. Priya): the caseload shows only your claims, with overview counts, filters, sort and paging. Open a claim to edit details, change status, add a note, upload/download a document and message a repairer.
- **As a supervisor** (e.g. Sarah): the caseload shows all claims and an Adjuster filter; open a claim to assign or reassign it.
- **Conflict handling:** open the same claim as two users (e.g. a second browser profile), save in one, then save in the other. The second sees "This claim was updated by someone else", the latest data is loaded, and only the fields they changed are kept.

## Tests and builds

```bash
dotnet test backend
```

```bash
cd frontend && npm test -- --watch=false && npm run build
```

Backend: xUnit tests for the claim state machine (every allowed and rejected transition, reason and amount rules), claim access rules, token creation and log masking. Frontend: Vitest tests for caseload query parsing and the claim form rules.

## Session and security notes

- Login sets an **HttpOnly session cookie** (`pv_access`, `SameSite=Strict`, `Path=/api`, 60 minutes). JavaScript never sees the token. There are no refresh tokens: after 60 minutes you sign in again.
- The JWT signing key and database password in `appsettings.Development.json` are **dev-only**. Outside Development, supply `Jwt:SigningKey` and `ConnectionStrings:Claims` through environment variables or a secret store (e.g. `Jwt__SigningKey`). The cookie is `Secure` unless `Jwt:CookieSecure` is `false`, which only the Development settings do for plain-HTTP localhost.
- Uploaded documents are stored under `backend/src/ClaimsWorkbench.Api/storage/` with generated names (git-ignored).
- Every response carries an `X-Trace-Id` header; error messages in the UI show the same value as "Reference: …".

## Development seed accounts

In Development the API applies migrations and seeds demo data on startup. **These passwords are for local development only.**

All accounts use the password `DevOnly-Pass1!`.

| Name | Email | Role | Markets |
|---|---|---|---|
| Sarah Mitchell | sarah.mitchell@protectyou.example | Supervisor | all |
| Rahul Verma | rahul.verma@protectyou.example | Supervisor | all |
| Priya Sharma | priya.sharma@protectyou.example | Adjuster | UK, IE, IN |
| Ahmed Al-Mansouri | ahmed.almansouri@protectyou.example | Adjuster | AE, IN |
| Wei Ling Tan | wei.ling.tan@protectyou.example | Adjuster | SG, AU |
| Liam Walker | liam.walker@protectyou.example | Adjuster | AU, UK, IE |

Seed data also includes 8 repairers, 20 policies (2 expired, so some claims show the "loss date not covered" warning) and 40 claims spread across every status, market and loss type, with SLA-overdue claims and unread repairer replies. To reseed from scratch:

```bash
cd backend && dotnet ef database drop -f --project src/ClaimsWorkbench.Api
```

## API documentation (Development only)

With the API running, open **Swagger UI** at http://localhost:5080/swagger (the raw OpenAPI document is at `/openapi/v1.json`).

1. Call `POST /api/v1/auth/login` with one of the seed accounts above.
2. The response sets an HttpOnly session cookie; the browser sends it with every later call from Swagger UI. There is no **Authorize** button and nothing to copy.
3. The session lasts 60 minutes; log in again for a new one, or call `POST /api/v1/auth/logout` to end it.

From curl, keep the cookie in a jar: `curl -c jar.txt …/auth/login …`, then `curl -b jar.txt …/claims`.

## Documentation

| File | Purpose |
|---|---|
| [`CLAUDE.md`](CLAUDE.md) | Rules the AI assistant must follow on this project |
| [`docs/api-contract.md`](docs/api-contract.md) | API contract v1, written before implementation |
| [`docs/FUTURE.md`](docs/FUTURE.md) | Deferred features and how they would fit the design |
| [`AI_JOURNAL.md`](AI_JOURNAL.md) | Running log of AI-assisted decisions |
