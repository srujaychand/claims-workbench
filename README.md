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

## Key design decisions

The full reasoning, including where I overrode the AI, is in [`AI_JOURNAL.md`](AI_JOURNAL.md). The API contract is in [`docs/api-contract.md`](docs/api-contract.md).

- **One API, modular monolith** (Claims, Documents, Messaging, Identity), not microservices. One team and one database, so splitting would add distributed transactions and make it harder to run locally without adding anything. The module boundaries are where Messaging or Notifications would be split out first.
- **Contract first.** REST + OpenAPI, with `docs/api-contract.md` committed before any code. Conventions: `/api/v1`, ProblemDetails errors, enums as strings, UTC dates, money as `{ amount, currency }`. The backend owns the contract; the frontend models mirror it.
- **PostgreSQL over SQLite** (the AI suggested SQLite for zero setup). Closer to production, and it gives `xmin` as a free concurrency token, `text[]` for adjuster markets and `jsonb` for timeline data. The cost is Docker on the reviewer's machine.
- **Angular + Angular Material over React.** An adjuster's day is forms and tables: Reactive Forms mirror the backend validation, HTTP interceptors handle the session cookie, errors and trace IDs in one place, router guards protect pages, and Material gives table, sort and paging out of the box. React is more flexible, but I would have had to choose and wire forms, data fetching and routing libraries inside the time box.
- **Frontend state with signals, no global store.** Caseload filters, sort and page live in the URL (shareable, survive refresh). The claim page has one small store holding the claim and its version, shared by the header, form, dialogs and tabs. NgRx would be overkill for two pages.
- **Status changes are actions, not field edits.** A server-side state machine with its own endpoint (`POST /claims/{id}/transitions`), reasons required for Awaiting info and Declined, an approved amount required (and capped at the coverage limit) for Approved. The API returns `allowedTransitions`, so the UI only offers valid moves.
- **Optimistic concurrency.** Every claim write sends `If-Match`; a stale write gets `409`. The UI then loads the latest claim and re-applies only the fields this user changed, so nobody silently overwrites a colleague. Notes, documents and messages never touch the claim row, so they cause no false conflicts.
- **Synchronous by default.** Everything the adjuster needs to be true immediately is synchronous, and the timeline entry is written in the same transaction as the change (an audit entry that can be lost isn't an audit). Repairer delivery and notifications would move to a transactional outbox and worker; I kept them synchronous to stay in the time box (design in `docs/FUTURE.md`).
- **Real authentication and authorisation**, not a fake user switcher (the AI's suggestion). Identity + JWT in an HttpOnly cookie; Adjuster and Supervisor roles; adjusters can only see and change their own claims (`403` with a clear message), supervisors see all and assign.
- **Failure handling.** Every response and log line carries a trace ID, shown in the UI as "Reference: …". 5xx errors never leak exception text. Uploads are checked by size, type and file signature, and the stored file is removed if saving its metadata fails. Dialogs and forms keep what the user typed when a save fails.

### Outstanding liability exposure

Not built in v1. This is how I would add it:

- **Per claim:** what we may still have to pay. For open claims not yet decided (New to Under review, Awaiting info): the estimated amount less the excess. For Approved but not yet Settled: the approved amount less the excess. Declined, Settled and Closed claims carry no exposure.
- **Totals per currency.** The six markets use different currencies, so totals are never added together without a dated FX rate source.
- **Where it shows:** an `exposure` list on `GET /claims/summary` (adjuster: own caseload; supervisor: all or one adjuster), shown as a caseload tile. The claim page already shows net payable.
- **Why it isn't built yet:** the definition (estimate vs reserve, how excess is treated) needs agreeing with claims finance, and in a real insurer the reserve usually comes from the reserving or finance system rather than the adjuster's estimate.

## Known gaps and what I would tackle next

About 5 hours of hands-on work, in several sessions on 6–7 December 2026. I prioritised a complete, secure adjuster workflow with correct concurrency over breadth (notifications, reporting, async delivery).

**Known gaps**

- No integration tests for the `403` (another adjuster's claim) and `409` (stale `If-Match`) paths; these were checked by hand with curl and in the browser. No frontend component or end-to-end tests.
- No outstanding exposure figures (see above).
- No approval authority limits: any adjuster can approve up to the policy coverage limit.
- Repairer messages are sent synchronously, so a slow repairer system would slow the request. Inbound replies are seeded, not received.
- No "unsaved changes" guard on the claim page, and the Back link does not restore caseload filters.
- No refresh tokens or server-side revocation; logout only clears the cookie.
- Net payable is calculated in the browser for display only.
- Claims are seeded; claim creation (first notice of loss), reopening and document deletion are out of scope.

**Next, in order**

1. Integration tests for the access and conflict rules (`WebApplicationFactory` + a Testcontainers PostgreSQL), because they protect the rules that matter most.
2. Exposure totals on the caseload summary, and approval authority limits per adjuster (supervisor sign-off above the limit).
3. Transactional outbox and worker for repairer delivery and notifications (`docs/FUTURE.md` §1, §3).
4. SLA monitoring job (`docs/FUTURE.md` §4).
5. Refresh tokens and server-side revocation, then blob storage for documents behind the existing `IFileStorage`.

## Documentation

| File | Purpose |
|---|---|
| [`CLAUDE.md`](CLAUDE.md) | Rules the AI assistant must follow on this project |
| [`docs/api-contract.md`](docs/api-contract.md) | API contract v1, written before implementation |
| [`docs/FUTURE.md`](docs/FUTURE.md) | Deferred features and how they would fit the design |
| [`AI_JOURNAL.md`](AI_JOURNAL.md) | Running log of AI-assisted decisions |
