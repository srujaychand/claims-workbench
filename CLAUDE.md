# CLAUDE.md — Rules for AI assistance on the Claims Workbench

> **New session? Read `docs/HANDOFF.md` first** for current state and the build plan.

These rules are **binding** for any AI assistant working in this repository. If a request conflicts with a rule here, say so and ask before proceeding. Do not silently break a rule.

---

## 0. How to work with me

1. **Push back.** If you disagree with a decision, say so, give the alternative and the trade-off, then let me decide.
2. **Ask before changing scope.** Anything not listed under "In scope" (§2) needs my explicit yes. Deferred items live in `docs/FUTURE.md`.
3. **The contract comes first.** Never add, remove or change an endpoint, DTO field or status code without updating `docs/api-contract.md` in the same commit.
4. **No new dependencies without saying so.** Name the package, why it's needed and the alternative.
5. **Keep the journal.** After every design decision, override or notable AI suggestion, append an entry to `AI_JOURNAL.md` (format in §10). I review it before each commit.
6. **Time box: 4 hours total.** Prefer the simplest thing that meets the rules. If something will take longer than planned, stop and tell me; don't gold-plate.

---

## 1. Product summary

ProtectYou Insurance processes **motor and property** claims across **six markets**. The Claims Workbench lets adjusters:
- see and prioritise their **caseload**
- review **claim details** (policy snapshot, loss details, claimant)
- **update claim status** through a controlled lifecycle
- **attach documents**
- **communicate with partner repairers**

---

## 2. Scope

**In scope**
- Real authentication: ASP.NET Core Identity + JWT bearer; roles `Adjuster`, `Supervisor`
- Caseload list (server-side filter, sort, paging) and summary counts
- Claim detail and editing of claim details
- Status transitions (server-enforced state machine)
- Assignment / reassignment (Supervisor only)
- Notes and activity timeline
- Document upload/download
- Repairer messages (**synchronous**: saved and marked `Sent` immediately)
- Optimistic concurrency
- PostgreSQL via Docker Compose; seed data

**Out of scope (see `docs/FUTURE.md`)**
Notifications, async reporting, outbox/background workers, SLA monitoring job, reopening closed claims, payments/reserves, refresh tokens, external identity provider, real partner integration, claim creation (FNOL), localisation.

---

## 3. Tech stack

| Layer | Choice |
|---|---|
| Backend | .NET 10 (LTS), ASP.NET Core Web API with controllers |
| ORM | EF Core + Npgsql |
| Database | PostgreSQL 17 (Docker Compose) |
| Auth | ASP.NET Core Identity + JWT bearer |
| API docs | Built-in OpenAPI (`Microsoft.AspNetCore.OpenApi`) + Swagger UI or Scalar in Development |
| Tests | xUnit |
| Frontend | Angular (current stable), standalone components, TypeScript strict mode |
| UI kit | Angular Material |

---

## 4. Architecture

**One service: a modular monolith.** One ASP.NET Core API, one database. No microservices, no message broker.

```
backend/
  src/ClaimsWorkbench.Api/
    Controllers/     one controller per resource (Auth, Claims, Activities, Documents, Messages, Reference)
    Services/        I<X>Service + <X>Service (one file each), outside-system interfaces
                     (IPolicyService, IRepairerGateway, IFileStorage), business rules (ClaimAccess)
    Repositories/    I<X>Repository + <X>Repository (one file each), read models: the DB layer
    Mappers/         <X>Mapper: entity / read model → DTO
    Dtos/            request and response shapes, one file per resource
    Domain/          entities, enums, ClaimStateMachine, ClaimRules, ActivityFactory
    Infrastructure/  DbContext, EF configurations, migrations, seed, outside-system adapters
                     (seeded policy service, fake repairer gateway, local file storage)
    Common/          ProblemDetails mapping, auth helpers, logging, results, paging
  tests/ClaimsWorkbench.Tests/
frontend/
  src/app/
    core/            auth service, interceptors, guards, API base config
    shared/          reusable components, pipes
    features/
      auth/          login page
      caseload/      list + summary chips + filters
      claim-detail/  header, policy snapshot, details form, tabs
    models/          TypeScript types matching docs/api-contract.md
docs/
```

**Layering: Controller → Service → Repository**, each behind an interface and registered in DI.

| Layer | Owns | Must not |
|---|---|---|
| **Controller** (`Controllers/`) | HTTP only: routes, model binding, `[Authorize]` role attributes, `If-Match`/`ETag` headers, mapping a service result to a status code and ProblemDetails | Contain business rules, call a repository or `DbContext` |
| **Service** (`Services/`: `I<X>Service` + `<X>Service`) | Business logic: claim access checks, state machine, validation beyond model binding, building activities, calling a mapper (`Mappers/`) to produce DTOs. Returns a result (success or a typed error), never an HTTP type | Use `DbContext` directly, know about HTTP |
| **Repository** (`Repositories/`: `I<X>Repository` + `<X>Repository`) | Data access: queries (filter, sort, page, projections), loading aggregates, adding rows, `SaveChangesAsync` (one call per use case, so a change and its activity share a transaction) | Contain business rules |

- **Organised by layer:** all controllers in `Controllers/`, services in `Services/`, repositories in `Repositories/`, mappers in `Mappers/`, DTOs in `Dtos/`. Each interface and each implementation has its own file.
- Repositories are **specific, not generic**: methods named for the use case (`GetCaseloadPageAsync`, `GetForUpdateAsync`), not `GetAll`/`Find(predicate)`.
- **Auth exception:** Identity's `UserManager` already is the data layer for users, so `IAuthService` uses it instead of a user repository.

**Rules**
- Controllers are pass-through: bind the request, call one service method, map the result to HTTP.
- **Business rules live in the backend.** The frontend never decides which transitions are allowed; it renders `allowedTransitions` from the API.
- **Never return EF entities from the API.** Always map to DTOs.
- Outside systems sit behind interfaces: `IPolicyService` (reads seeded policies), `IRepairerGateway` (fake partner, sync), `IFileStorage` (local disk).

---

## 5. Domain rules

### Claim status state machine (single source of truth: `Domain/ClaimStateMachine.cs`)

| From | Allowed to |
|---|---|
| `New` | `Assigned` |
| `Assigned` | `UnderReview` |
| `UnderReview` | `AwaitingInfo`, `Approved`, `Declined` |
| `AwaitingInfo` | `UnderReview` |
| `Approved` | `Settled` |
| `Declined` | `Closed` |
| `Settled` | `Closed` |
| `Closed` | *(none — reopening is out of scope)* |

- A **reason is required** for `AwaitingInfo` and `Declined`.
- **`approvedAmount` is required for `→ Approved`**, sent in the transition request. It must be > 0 and ≤ the policy's coverage limit, in the claim's currency. It is set **only** by this transition and is never editable through `PUT`. Before approval it is `null`.
- `New → Assigned` happens only through the assign endpoint, not the transitions endpoint.
- Every transition writes a `ClaimActivity` row **in the same transaction**.
- `PUT /claims/{id}` must **never** change `status` or `assignedAdjusterId`.

### Other rules
- Motor and property share one `Claim` table, with a `LossType` field and nullable type-specific fields (`VehicleRegistration`, `PropertyAddress`). Validate that the right one is present for the loss type.
- `ClaimantType`: `Policyholder` or `ThirdParty`.
- **SLA:** `SlaDueDate` is set from the market's SLA (config) when the claim is created. `IsSlaOverdue` = not closed and `SlaDueDate < now`. Computed at query time, **never stored as a flag**.
- **Policy coverage check:** `IsLossDateCovered` = loss date between policy inception and expiry. Computed, shown as a warning in the UI.
- **Activities are append-only.** Never update or delete them.

---

## 6. Data rules

- All timestamps are `timestamptz`, stored and returned in **UTC** (ISO 8601). The UI formats them for local display.
- Money: `decimal(18,2)` plus an ISO 4217 currency code. Never a float. API shape: `{ "amount": 1234.50, "currency": "GBP" }`.
- Enums are stored and serialised **as strings**.
- **Optimistic concurrency** on `Claim` uses PostgreSQL's `xmin` system column (`.IsRowVersion()`), exposed as `version` and the `ETag`.
- **Do not put "last activity" or counters on the `Claim` row.** Adding a note, document or message would change `xmin` and cause false 409 conflicts. Compute these from child tables.
- Migrations are committed. The app applies migrations and seeds data automatically **in Development only**.
- **Seed data:** 2 supervisors, 4 adjusters, 6 markets, ~8 repairers, ~20 policies, ~40 claims spread across every status, loss type and market, with some SLA-overdue claims and unread repairer messages.

---

## 7. API rules (full detail in `docs/api-contract.md`)

- Base path: `/api/v1`. JSON, camelCase.
- Errors are **ProblemDetails** (RFC 9457); validation errors use `ValidationProblemDetails`. Always include `traceId`. Never leak stack traces or exception messages.
- Status codes: `400` validation · `401` not authenticated · `403` not allowed (role can't do this, **or the claim is assigned to another adjuster** — the response says so clearly, e.g. "Claim CLM-… is assigned to another adjuster") · `404` claim doesn't exist · `409` version conflict · `422` invalid transition · `428` missing `If-Match`.
- `GET /claims/{id}` returns an `ETag`. Requests that change the claim row (`PUT`, transitions, assign) **require** `If-Match`.
- Appending children (notes, documents, messages) does **not** require `If-Match`.
- Paged lists: `{ items, page, pageSize, totalCount }`. `page` starts at 1; `pageSize` defaults to 20, maximum 100.
- Claim responses include `allowedTransitions`, already filtered by what the current user may do.

---

## 8. Security rules

- **Every endpoint requires authentication** except `POST /auth/login` and `/health`.
- **Resource-based authorisation, enforced in the backend:**
  - An `Adjuster` can see and change **only the claims assigned to them**.
  - A `Supervisor` can see all claims and is the only role that can assign or reassign.
- **Never trust IDs from the client for identity.** The current user comes from the JWT only.
- Passwords are hashed by Identity. Seed passwords are dev-only and listed in the README.
- The JWT signing key comes from configuration/environment. The dev key lives in `appsettings.Development.json` and is clearly labelled as dev-only. **Never hard-code secrets elsewhere.**
- Tokens are short-lived (60 minutes); there are no refresh tokens (known gap).
- **Document uploads:** max 10 MB; allow-list of `application/pdf`, `image/jpeg`, `image/png`; check the extension as well as the content type. **Store files under a generated name** (GUID), never the user's file name (prevents path traversal). Downloads use `Content-Disposition: attachment`.
- CORS is limited to the Angular dev origin.
- **Session token in an HttpOnly cookie** (`pv_access`, `SameSite=Strict`, `Path=/api`, `Secure` outside local Development), set by login and cleared by logout. JavaScript never sees the token: not in the response body, memory or web storage. The API also accepts `Authorization: Bearer` (tests, tools). Never log tokens.

---

## 8a. Logging and tracing rules

**Principle: don't put PII into logs in the first place.** Masking is only a safety net.

- **Library:** built-in `Microsoft.Extensions.Logging` with the **JSON console** formatter and scopes enabled. No Serilog (decision in the journal).
- **Log IDs, not people.** Allowed: `ClaimId`, `ClaimNumber`, `UserId`, `RepairerId`, `DocumentId`, statuses, counts, durations.
- **Never log:** names, emails, phone numbers, addresses, vehicle registrations, request/response bodies, passwords, JWTs or `Authorization` headers, note text, message bodies, document contents or original file names.
- **Structured templates only:** `logger.LogInformation("Claim {ClaimId} moved {From} -> {To}", …)`. No string interpolation or concatenation in log calls. Prefer source-generated `[LoggerMessage]` methods for business events.
- **Masking helper** (`Common/Logging/Pii.cs`) for the rare unavoidable case, e.g. a failed login logs `p***@protectyou.example`.
- **EF Core:** `EnableSensitiveDataLogging` is **never** turned on, in any environment. SQL command logging only in Development.

**One trace ID end to end**
- Use the built-in W3C trace ID (`Activity.Current.TraceId`). **Do not invent a custom correlation-ID scheme.** An incoming `traceparent` header is honoured automatically.
- Middleware adds a log scope with `TraceId` and, once authenticated, `UserId`. Claim endpoints add `ClaimId` to the scope.
- Every response carries an **`X-Trace-Id`** header. Every ProblemDetails includes `traceId` (the same value).
- Angular shows the trace ID on error messages ("Reference: 4bf92f35…") so users can report it.

**Levels**
| Level | Use for |
|---|---|
| Information | One summary line per request: method, **route template** (not the raw URL), status, duration ms, `UserId`, `TraceId`. Business events by ID: status changed, assigned, document uploaded, message sent |
| Warning | 401, 403, 409, 422 responses; failed login (masked email) |
| Error | Unhandled exceptions, with full exception detail **in the log only**. The client gets a generic 500 ProblemDetails with `traceId` |

**Logs ≠ audit.** The claim timeline (`ClaimActivity`) is the business audit record; logs are for operations and debugging. Don't use one in place of the other.

---

## 9. Frontend rules

- Standalone components, feature folders, lazy-loaded routes.
- **Component files:** styles always in a separate `.scss` (`styleUrl`), using only `var(--pv-…)` tokens from `src/styles/_tokens.scss`; templates in a separate `.html` (`templateUrl`) unless the template is a single line.
- One service per API resource (`ClaimsApi`, `DocumentsApi`, …), using `HttpClient`.
- **Interceptors:** send API requests with credentials (the session cookie); handle `401` (redirect to login); map ProblemDetails to user-friendly messages.
- **Reactive Forms** with validation that mirrors the backend. The backend stays authoritative.
- **409 handling:** show "This claim was updated by someone else," then reload. Don't lose the user's input silently.
- **422 handling:** show the server's `detail` message.
- Route guard for authentication; a role check hides supervisor-only actions. Hiding is cosmetic: **the backend enforces it.**
- TypeScript models in `models/` must match the contract exactly.
- No business rules in components. If you find yourself writing `if (status === ...)` to decide what's allowed, use `allowedTransitions` instead.

---

## 10. AI journal format (`AI_JOURNAL.md`)

Append a new entry after each decision point:

```
## YYYY-MM-DD HH:MM — <topic>
**Asked:** what I asked the AI
**AI proposed:** the key suggestions
**AI pushed back on:** (if any)
**I decided:** the decision; mark **Overrode AI** where applicable
**Why:** my reasoning
```

Also log: AI mistakes caught during review, generated code that was rejected or rewritten, and time-box adjustments.

---

## 11. Git rules

- Small commits in **Conventional Commits** style: `feat:`, `fix:`, `docs:`, `test:`, `chore:`, `refactor:`.
- One logical change per commit. The contract and journal are updated in the same commit as the code they describe.
- Commit order shows the process: contract → backend skeleton → domain → API features → frontend → docs.
- Never commit `bin/`, `obj/`, `node_modules/`, uploaded files, `.env` or real secrets.
- Commit **module by module, or one small feature at a time**, so each commit can be reviewed on its own.

### Commit message format

A reviewer or developer should understand the commit from `git log` alone, without opening the diff.

```
<type>(<scope>): <what was done, imperative, ≤ 72 chars>

<High-level details: 2–6 bullets>
- What changed: the main pieces added or modified
- Why: the decision or rule behind it (link a CLAUDE.md § or journal entry)
- Contract / journal: what was updated in this commit, or "no contract change"
- Verified: how it was checked (build, tests, manual curl, ng build)
- Known gaps / follow-ups, if any
```

- **First line:** what we did. Conventional type, optional scope (`backend`, `frontend`, `claims`, `auth`, `docs`…), imperative mood, no trailing full stop.
- **Body:** a blank line, then the high-level details above. Explain *what* and *why*, not a line-by-line diff.
- Example:
  ```
  feat(backend): add API skeleton with health, ProblemDetails and trace logging

  - Solution with Api and xUnit test projects; Postgres 17 in docker-compose
  - /health checks DB connectivity; every error is ProblemDetails with traceId
  - X-Trace-Id header + JSON console logs with one summary line per request (§8a)
  - Contract: traceId examples now use the 32-hex W3C trace ID
  - Verified: dotnet build/test, curl /health, 404 body, traceparent honoured
  ```

---

## 12. Testing rules

- **Required:** unit tests for `ClaimStateMachine` (every allowed and every rejected transition; reason-required rules).
- **If time allows:** integration tests for authorisation (adjuster can't access another adjuster's claim → 403; adjuster can't assign → 403) and for concurrency (stale `If-Match` → 409).
- `dotnet build`, `dotnet test` and `ng build` must pass before every commit that touches code.

---

## 13. Definition of done

- [ ] Runs from the README: `docker compose up -d`, `dotnet run`, `npm start`
- [ ] Log in as an adjuster → caseload shows only their claims, with summary counts and filters
- [ ] Open a claim → edit details, change status, add a note, upload/download a document, message a repairer
- [ ] Log in as a supervisor → see all claims, reassign a claim
- [ ] Stale edit → 409 handled in the UI
- [ ] State machine tests pass
- [ ] README, contract, FUTURE and journal are up to date
