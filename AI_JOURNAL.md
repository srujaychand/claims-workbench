# AI Working Journal

A running log of how AI (Claude) was used while building the Claims Workbench: what I asked, what the AI proposed, where it pushed back, and what **I** decided and why. Entries where I overrode the AI are marked **Overrode AI**.

Times are IST (UTC+05:30). Time spent: about 5 hours of hands-on work (the brief's hard cap), in several sessions between the evening of 6 December and the evening of 7 December. Entry times are when the work or decision happened; some steps were committed later, so a commit in `git log` can be later than the journal entry for the same step.

---

## 2026-12-06 22:28 — Kickoff: domain entities and adjuster needs

**Asked:** What are the core entities (claim, claimant, policy, event, document)? What does an adjuster need to see to manage their workload?

**AI proposed:**
- Split my "event" into **loss details** (fields on Claim) and **ClaimActivity** (audit and timeline).
- Claimant ≠ policyholder (third-party motor claims), so `ClaimantType` on Claim instead of a full Party model.
- Added **Adjuster, Repairer, Message, Market**.
- Status as a **server-enforced state machine**, exposing `allowedTransitions` to the UI.
- **Optimistic concurrency** (version / ETag / If-Match → 409).
- Adjuster home = a prioritised **work queue**, not a charts dashboard. Key idea: "ball in whose court" (awaiting me vs awaiting others).
- Strengthen my Angular justification with concrete features: Reactive Forms, HttpClient interceptors, DI, router guards.

**AI pushed back on:** "event" being ambiguous; building a stats dashboard.

**My take:** Accepted the entity changes and the work-queue framing.

---

## 2026-12-06 22:50 — Decisions on model, database, auth, scope

| Question | AI recommended | I decided |
|---|---|---|
| Motor vs property | (a) Single Claim table + `LossType` | **(a)** |
| Database | SQLite (zero setup for reviewer) | **PostgreSQL** — **Overrode AI** |
| Auth | Fake adjuster switcher | **Real auth + security** — **Overrode AI** |
| Notifications | Out of scope | **In scope** (later reversed, see 23:03) |

**Why I overrode:** PostgreSQL is closer to production; Docker is a reasonable requirement for a reviewer. Security matters in an insurance domain, so a fake switcher would undersell the design.

**AI's adjustments after my decisions:**
- Postgres: use the `xmin` system column as the concurrency token (Npgsql `.IsRowVersion()`).
- Auth: ASP.NET Core Identity + JWT, roles **Adjuster / Supervisor**, resource-based authorization (adjusters can only change their own claims). Pushed back on an external IdP and refresh tokens because of time.
- Trade-off noted: JWT in memory/sessionStorage (XSS exposure) vs httpOnly cookie (needs CSRF).

**Asked:** What should be sync vs async? One service or several? Who defines the frontend–backend contract?

**AI proposed:**
- Sync: everything the adjuster needs to be true immediately (reads, edits, status transitions, uploads). **Audit entries in the same transaction** — an audit record that can be lost isn't an audit.
- Async: anything involving other people, outside systems or time passing, via a **transactional outbox** and an in-process worker. Pushed back on RabbitMQ/Kafka as infrastructure for show.
- **One service, modular monolith** (Claims, Documents, Messaging, Identity). Pushed back on microservices (distributed transactions, harder for a reviewer to run).
- External systems simulated behind interfaces: `IPolicyService`, `IRepairerGateway`.
- Contract: REST + OpenAPI. **Code-first, but commit a contract doc before writing code** so git history shows contract-first thinking. Conventions: `/api/v1`, ProblemDetails, ETag/If-Match, 409/422/403/428, enums as strings, UTC dates, money as `{amount, currency}`.

---

## 2026-12-06 22:57 — Status transition endpoint

**Asked:** For an example of `POST /api/v1/claims/{id}/transitions`.

**AI explained:** A status change is an **action**, not a field edit: it validates the move, may require a reason, writes audit and is concurrency-checked. So it has its own endpoint, and `PATCH /claims/{id}` rejects status changes. Error cases: 422 invalid transition, 409 version conflict, 403 not your claim, 400 missing reason, 428 missing If-Match.

**Decision:** Reopening closed claims left out; listed as a known gap.

---

## 2026-12-06 23:03 — Notifications parked

**Decided (my call):** Park notifications — the brief doesn't ask for them.

**AI agreed**, noting the caseload still shows what needs attention through computed flags (unread repairer messages, SLA overdue). Offered a choice: (a) keep a small outbox just for repairer message delivery, or (b) go fully synchronous.

---

## 2026-12-06 23:07 — Fully synchronous; future work documented

| Question | AI recommended | I decided |
|---|---|---|
| Repairer message delivery | (a) Small outbox + worker | **(b) Fully synchronous** — **Overrode AI** |

**Why:** Time box. Async design is documented instead of half-built.

**Asked:** For a document of future enhancements. Created `docs/FUTURE.md`: notifications (in-app + email via outbox), **async reporting** (202 Accepted + job resource, email/in-app notification with link when ready), async repairer delivery, SLA job, reopen/payments/fraud, security hardening, platform/scale.

**Scope now:**
- **In:** auth (Identity + JWT, Adjuster/Supervisor, can only change own claims), caseload with filters and summary, claim detail, status transitions, notes/timeline, documents, repairer messages (sync), optimistic concurrency, PostgreSQL.
- **Deferred:** see `docs/FUTURE.md`.

**Next:** Write `CLAUDE.md` (rules for AI) and `docs/api-contract.md` as the first commits.

---

## 2026-12-06 23:10 — Repo set up; CLAUDE.md drafted

**Asked:** Create the project, initialise the repo, then write `CLAUDE.md` and the contract.

**AI did:** Initialised git, made the first commits (structure; journal + FUTURE.md), drafted `CLAUDE.md` covering scope, architecture, domain/state-machine rules, data, API, security, frontend, testing, git and journal rules, and a definition of done.

**Process note — I stopped the AI mid-task.** I interrupted before it wrote the contract and asked to review it first. Writing the contract once, after review, is cheaper than rewriting it. From here on, design docs are reviewed in chat before they're written.

---

## 2026-12-06 23:21 — Contract review

**AI proposed three changes from earlier discussion:**

| Change | AI reasoning | I decided |
|---|---|---|
| Another adjuster's claim → `404` instead of `403` | A 403 confirms the claim exists, so IDs could be probed | **`403` with a clear message** — **Overrode AI** |
| `PUT /claims/{id}` instead of `PATCH` | Partial updates in .NET can't easily tell "not sent" from "null" | Accepted |
| No "last activity" column on Claim | With `xmin` as the version, child inserts would cause false 409s | Accepted |

**Why I overrode the 404:** Users are internal adjusters. Knowing a claim exists but belongs to someone else is useful (e.g. "who has this one?") and not a meaningful leak inside the company. A clear 403 message is more helpful.

**Also decided:**
- Claim creation stays out: claims come from a separate first-notice-of-loss system and are seeded.
- Keep a **development-only** endpoint to simulate a repairer reply, for the demo.
- Six assumed markets: UK, IE, IN, AE, SG, AU (brief doesn't name them).

**I asked for:** estimated *and* approved amount in the caseload list.

**AI pushed back on how:** approving a payout is a decision, not a form edit. So `approvedAmount` is set **only** by the `→ Approved` transition (required there, > 0, ≤ coverage limit), recorded in the timeline, never editable via `PUT`. Excess shown separately: approved − excess = net payable, display only.

**I asked:** Does claim detail repeat the list fields, or use foreign keys?

**AI explained:** Detail is a **superset** of the list item (`ClaimDetail extends ClaimListItem`) with related data embedded as small objects (`assignedAdjuster: {id, name}`, `policy: {...}`), not bare foreign keys. The database is normalised; the API is shaped per screen. Rejected alternatives: detail-only extras merged client-side (breaks on deep links, stale data); bare IDs fetched separately (more requests and endpoints).

**I decided:** Accepted all three.

---

## 2026-12-06 23:25 — API contract v1 written

`docs/api-contract.md` written in one pass after review, before any code. Covers conventions, status codes with ProblemDetails examples, the role/authorisation matrix, enums, markets with currency and SLA days, the state machine, shared shapes and every endpoint with request/response examples and rules.

Small additions made while writing (flagged for review):
- `closedAt` on the claim, so `daysOpen` stops counting at closure.
- Assigning requires the adjuster to cover the claim's market; messaging requires the repairer to be in the claim's market.
- Edits, uploads and outbound messages are blocked on `Closed` claims (`422`); notes are always allowed. `PUT` is also blocked on `Settled`.
- `GET /adjusters` includes `openClaimCount` to help supervisors balance workload when reassigning.
- Closed claims are hidden from the caseload unless the `status` filter asks for them.

**I decided:** Accepted all five.

---

## 2026-12-06 23:29 — Logging and tracing strategy

**I asked for:** a logging strategy that redacts PII and uses one trace/correlation ID throughout, to make bugs traceable.

**AI pushed back on:**
- **Redaction as the main strategy.** Scrubbing after the fact always misses something (a name inside a note). The primary rule is *don't log PII at all*: log IDs, never names, contact details, bodies or tokens. Masking is only a safety net.
- **A custom correlation-ID header.** ASP.NET Core already gives every request a W3C trace ID, which tracing tools understand. Use it everywhere instead of inventing one.

**AI proposed:** the trace ID in every log line (via scope), an `X-Trace-Id` response header, `traceId` in every error, and Angular showing "Reference: …" on errors. Request summary logs use the route *template*. EF sensitive-data logging always off. Logs (operations) kept separate from the claim timeline (business audit).

| Option | AI recommended | I decided |
|---|---|---|
| Logging library | (a) Built-in logging + JSON console | **(a)** |

Serilog and `Microsoft.Extensions.Compliance.Redaction` noted in `docs/FUTURE.md` as upgrades.

---

## 2026-12-06 23:32 — Moving the build to my laptop

**Decided:** Build on my own machine with Claude Code, not in the chat's cloud workspace. AI wrote `docs/HANDOFF.md` (state, decision summary, step-by-step build plan with time budget, kickoff prompt) so a fresh Claude Code session starts with full context. `CLAUDE.md` points to it.

---

## 2026-12-06 23:50 — Commit message format

**Asked:** Add a commit message format to `CLAUDE.md` so a reviewer or developer can follow the work from `git log`: first line says what was done, then high-level details. Commit module by module / small feature by feature.

**AI proposed:** Conventional Commits subject (`type(scope): imperative summary`, ≤ 72 chars), blank line, then 2–6 bullets: what changed, why (rule/journal link), contract/journal impact, how it was verified, known gaps. Added to `CLAUDE.md` §11 with an example.

**I decided:** Accepted. Committed on its own before the backend skeleton so every code commit follows it.

---

## 2026-12-06 23:55 — Step 2: backend skeleton

**Asked:** Build step 2 (solution, API + test projects, docker-compose, config, `/health`, ProblemDetails, trace ID + logging middleware).

**AI did / proposed:**
- `backend/ClaimsWorkbench.slnx` (the .NET 10 default solution format), `ClaimsWorkbench.Api` (controllers) and `ClaimsWorkbench.Tests` (xUnit). Template samples removed.
- **New dependencies (named per §0.4):**
  - `Npgsql.EntityFrameworkCore.PostgreSQL` **10.0.4**: the EF Core provider from the agreed stack. Pinned, because the latest (11.0.0) targets .NET 11 only.
  - `Scalar.AspNetCore`: API reference UI in Development. The alternative was Swashbuckle Swagger UI, which .NET 9+ templates no longer include. Scalar works directly with the built-in OpenAPI document.
  - **Not added:** a health-check NuGet package. `/health` uses a 10-line `IHealthCheck` calling `Database.CanConnectAsync()`.
- **Trace ID: pushed back on an inconsistency in the contract.** CLAUDE.md §8a says `X-Trace-Id` and ProblemDetails `traceId` carry the *same* W3C trace ID, and the UI shows "Reference: 4bf92f35…". But the contract examples showed `"00-…-01"`, which is ASP.NET's default `Activity.Id` (the full `traceparent`, not the trace ID). The AI set `traceId` to the 32-hex `TraceId` everywhere and fixed the contract examples in the same commit.
- TraceId/SpanId already land in every log scope via the built-in `ActivityTrackingOptions`, so the middleware doesn't add them again. The **`UserId` scope is added in step 5**, once authentication exists. The per-request summary line already reads `UserId` from the principal.
- Request summary middleware runs after routing, so it logs the **route template**. Levels: Info / Warning (401, 403, 409, 422) / Error (5xx).
- 5xx ProblemDetails are forced to a generic title/detail in every environment, so exception text can't leak.
- Dev runs **HTTP only on port 5080** (no HTTPS redirect) to keep the Angular proxy/CORS setup simple. TLS would sit at the ingress in a real deployment.
- CORS exposes `ETag`, `Location` and `X-Trace-Id` so Angular can read them.
- JWT settings sit in config now (empty in `appsettings.json`, dev key in `appsettings.Development.json`, labelled dev-only). They're wired up in step 5.

**Environment note:** Colima's Docker works, but the `docker compose` CLI plugin isn't installed. The DB for this step was started with an equivalent `docker run` using the same image, credentials and volume name.

**Verified:** `dotnet build` (0 warnings), `dotnet test` (no tests yet; state machine tests come in step 4). `/health` → 200 with DB up. Unknown route → 404 `application/problem+json` with `traceId` matching `X-Trace-Id`. An incoming `traceparent` is honoured. `/openapi/v1.json` and `/scalar/v1` → 200. Logs are JSON with TraceId in scope.

---

## 2026-12-07 00:20 — Step 3a: domain model, EF Core and first migration

**Asked:** Build step 3 (domain entities, EF configuration, first migration, seed data). Committed in two parts (model, then seed) per the module-by-module commit rule.

**AI proposed / did:**
- **Moved the Identity data model forward from step 5.** Claims, activities, documents and messages reference users by foreign key. If the Identity tables arrived in step 5, the first migration would be rewritten straight away. `ClaimsDbContext` now extends `IdentityDbContext<AppUser, IdentityRole<Guid>, Guid>`. **JWT login, `/auth/me` and access checks remain step 5.**
- **New dependencies (§0.4):** `Microsoft.AspNetCore.Identity.EntityFrameworkCore` 10.0.15 (Identity, from the agreed stack) and `Microsoft.EntityFrameworkCore.Design` 10.0.15 (needed to generate migrations; private asset, not shipped). `dotnet-ef` 10.0.15 is installed as a **local tool** (`backend/dotnet-tools.json`) so a reviewer gets the same version with `dotnet tool restore`.
- **Money:** each claim and policy stores its ISO currency **once** (it never changes, per the contract), with `decimal(18,2)` amounts. DTOs map these to `{ amount, currency }`. The alternative, a currency column per amount, would allow mismatched currencies on one claim.
- Enums stored as strings by convention. `AppUser.Markets` is a PostgreSQL `text[]`, so "adjuster covers market" is a simple array check. `Claim.Version` maps to `xmin`. Indexes for the caseload query (`AssignedAdjusterId, Status`), the default sort (`SlaDueDate`) and child lookups.
- Activity `data` is stored as `jsonb` and built in one place (`Domain/ActivityFactory.cs`), so the seeder and later services produce identical shapes.

**I asked:** "What is actor here? Can we use the same name for the same use case?"

**AI explained:** "actor" was the user who performed a timeline action. The same idea is called `uploadedBy` on documents and `sentBy` on messages.

**I decided:** Use one naming pattern everywhere: `<verb>By` / `<verb>At`. The activity field is now **`createdBy`** (pairs with `createdAt`). **Contract updated** (`actor` → `createdBy`, convention noted in §5.3).

**AI mistake caught during review:** A global "omit nulls" JSON setting dropped `"fromAdjuster": null` from `Assigned` activities, but the contract says `UserRef | null`. Nulls are now written, and only `reason`/`approvedAmount` (optional in the contract) are left out.

---

## 2026-12-07 00:25 — Step 3b: market configuration and development seed data

**AI did:**
- Market currency and SLA days live in the `Markets` config section, loaded into `MarketCatalog`. It fails fast at startup if a market is missing, and `SlaDueDate` is computed from it (CLAUDE.md §5).
- `DevDataSeeder` runs **in Development only**: applies migrations, then seeds once (skips if users exist). It seeds 2 supervisors, 4 adjusters (password-hashed through Identity's `UserManager`; dev password in the README), 8 repairers, 20 policies (2 expired → "not covered" warnings) and 40 claims (5 per status, every market × loss type).
- Data is deterministic (derived from the row index) but **dated relative to now**, so there are always SLA-overdue and due-soon claims whenever the reviewer runs it.
- Each claim's timeline matches its status (Created → Assigned → transitions with reasons and approved amounts), plus notes and repairer threads, some unread.
- No seeded documents: there would be no files on disk behind them.

**AI mistake caught during review:** All seeded `Closed` claims took the Declined path, because the alternation used `i % 2` and every Closed index is odd. It now alternates on `i / 8`, giving a mix of settled and declined closures.

**Verified:** checked in psql: 5 claims per status, all 6 markets × both loss types, 8 SLA-overdue, 2 due within 48h, 4 not covered, 10 unread inbound messages, approved amounts only on Approved/Settled/settled-Closed claims, `"fromAdjuster": null` written on first assignment. README emails match the seeded users.

---

## 2026-12-07 00:40 — Step 4: ClaimStateMachine and unit tests

**Asked:** Build step 4 (state machine + unit tests).

**AI did / proposed:**
- `Domain/ClaimStateMachine.cs` is pure (no DB, no user): the lifecycle table, `TransitionTargets(from)` and `Validate(from, to, reason, approvedAmount, coverageLimit)`. Who may act (adjuster on own claim vs supervisor) stays in the claim service (step 6), which filters the targets into `allowedTransitions`. This keeps the state machine testable and the authorisation rule in one place.
- `New → Assigned` is in the lifecycle (`IsInLifecycle`) but **not** in `TransitionTargets`, because it happens only through the assign endpoint.
- `Validate` returns a closed result type that maps straight onto status codes: `Valid`, `InvalidTransition` (→ 422 with `allowedTransitions` and the contract's detail text) or `Invalid` (→ 400 with camelCase field errors).
- **Order of checks:** an invalid move is reported before field errors. A request for `UnderReview → Settled` with a bad amount returns 422, not 400, because the move itself is the real problem.
- Field rules: `reason` required (non-blank) for AwaitingInfo/Declined, optional elsewhere, max 1000 chars. `approvedAmount` required for Approved only, > 0, ≤ coverage limit (the limit itself is allowed), and rejected on any other transition. All field errors are reported together.

**Tests (107):**
- The expected table is written out in the test from CLAUDE.md §5, not read from the implementation.
- Every allowed pair (8) and every rejected pair (56) of the 8×8 status grid is covered.
- Also covered: New→Assigned only via assign, Closed has no exits, reason required/optional/length, approved-amount bounds and placement, and multiple errors reported together.

**AI mistake caught during review:** The first version fed approved amounts through `InlineData` doubles. Three cases failed to bind (int literal → `double?`), and money shouldn't pass through floating point anyway. Switched to `TheoryData<decimal>`.

**Verified:**
- `dotnet build` (0 warnings) and `dotnet test`: 107 passed.
- **Mutation check:** removing `UnderReview → Declined` from the state machine fails 14 tests; restoring it brings all 107 back to green.

---

## 2026-12-07 01:00 — Timestamps as UTC DateTime

**I asked:** What a proposed custom JSON converter was for.

**AI explained:** The contract and CLAUDE.md §6 show UTC timestamps as `…Z`. With `DateTimeOffset`, System.Text.Json writes `+00:00` instead. The converter would force `Z`. AI offered three options: keep a converter, switch entities to UTC `DateTime` (Npgsql maps `timestamptz` ↔ `DateTime` with `Kind=Utc`, and STJ writes `Z` by default), or accept `+00:00` and change the contract examples.

**I decided:** Switch to UTC `DateTime`. No custom converter, and no schema change (columns stay `timestamptz`).

**AI did:** Replaced `DateTimeOffset` with `DateTime` in the domain, activity factory, market catalog and seeder. EF reported no schema change. But the generated migration code still named `DateTimeOffset` as the CLR type, so `InitialCreate` was **regenerated** (nothing shared yet, local DB dropped) to keep migration code and model in step. Identity's own `LockoutEnd` stays `DateTimeOffset`.

**Verified:** `dotnet build` (0 warnings), `dotnet test` 107/107, reseeded from scratch: same distribution (8 SLA-overdue), columns are `timestamp with time zone`.

---

## 2026-12-07 01:05 — Layering: controller → service → repository

**I asked:** To follow a service and repository pattern with interfaces and implementations, so the code is loosely coupled.

**AI proposed:** Service interfaces (`IAuthService`, `ITokenService`, `IClaimService`…) with controllers depending only on them. **Pushed back on a repository layer** over EF Core:
- `DbContext` is already a unit of work with `DbSet` repositories.
- A repository either hides the composable query the caseload needs (filter/sort/page) or grows many special methods.
- The change + activity in one transaction with `xmin` checks is simplest with one `DbContext`.
- ~30–45 min of boilerplate in a tight time box.

Offered a middle option: a few targeted query interfaces.

**I decided:** **Overrode AI.** Use services with interfaces for auth, *and* repositories for the rest, so the DB layer is separate, business logic lives in services, and controllers are pass-through only.

**Why:** Clear separation of concerns: each layer has one job and can be tested or replaced on its own.

**How the AI's concerns are handled:** Repositories are **specific** (use-case methods such as `GetCaseloadPageAsync`, not a generic `IRepository<T>`), so query composition stays inside the repository. One `SaveChangesAsync` per use case on the shared scoped `DbContext` keeps a change and its activity in one transaction. For auth, Identity's `UserManager` is the data layer (no user repository). The layer table is in `CLAUDE.md` §4.

---

## 2026-12-07 01:35 — Step 5a: authentication (JWT login, /auth/me, roles)

**Asked:** Build step 5 (Identity + JWT login, `/auth/me`, roles, claim access checks). Committed in two parts: auth, then claim access rules.

**AI did / proposed:**
- **Layering applied** (CLAUDE.md §4): `AuthController` is pass-through → `IAuthService` (business logic, Identity's `UserManager` as data layer) → `ITokenService`. Services return `ServiceResult<T>` / `ServiceError` (no HTTP types). `ApiControllerBase` maps errors to ProblemDetails through the framework factory, so `traceId` is always present.
- **New dependency (§0.4):** `Microsoft.AspNetCore.Authentication.JwtBearer` 10.0.15. It's the agreed stack; the alternative of hand-rolled token validation isn't worth the risk.
- JWT: HS256, 60 minutes, claims `sub`/`name`/`email`/`role`. Inbound claim mapping is off, so the API reads exactly what it issues. The signing key must be ≥ 32 bytes, and issuer/audience must be set, or the app **fails at startup**.
- **Fallback authorisation policy:** every endpoint requires an authenticated user unless marked `[AllowAnonymous]` (login, `/health`, dev-only OpenAPI/Scalar). New endpoints are secure by default.
- **Login hardening:** one generic 401 for unknown user, wrong password, locked out or no role. **Identity lockout on** (5 failures → 5 minutes). Contract updated to say so. Failed logins log at Warning with the **masked** email (`l***@protectyou.example`) and a reason; successful logins log the user ID only.
- `UserId` is now added to the log scope after authentication, completing the §8a scope (TraceId + UserId).

**I asked:** Remove the CLAUDE.md reference from the token-expiry startup error. Done: runtime messages don't cite internal docs.

**AI mistakes caught during review:**
- Validation attributes were placed on record *properties* (`[property: Required]`). MVC throws for that on positional records, so **every login returned 500**. Caught by the end-to-end check; it also confirmed the 500 body is generic with no exception text.
- Validation error keys came out PascalCase (`Email`) but the contract uses camelCase. Fix: `SystemTextJsonValidationMetadataProvider`, plus request DTOs as **classes with init-only properties** (the provider doesn't rename record constructor parameters). Request DTOs follow this from now on.
- `Claim` (domain) clashed with `System.Security.Claims.Claim`. It's aliased as `SecurityClaim` where both are needed.

**Verified:**
- `dotnet build` (0 warnings) and `dotnet test` 128/128: state machine, plus token issue/validate/expiry/wrong key, startup key checks, role parsing and email masking.
- End to end against Postgres: login 200 with `expiresAt` in `…Z` and the user DTO (adjuster and supervisor); `/auth/me` 200.
- Rejections: no token, bad token, wrong password and unknown user are identical 401 ProblemDetails; bad body → 400 with camelCase keys; lockout → 401 after 5 failures; `/health` anonymous 200.
- Logs: UserId in scope on authenticated requests; no passwords, tokens or full emails.

---

## 2026-12-07 01:40 — Step 5b: claim access rules

**AI did:** `Features/Claims/ClaimAccess.cs`, pure functions:
- `Check(user, assignedAdjusterId, claimNumber)`: a Supervisor can access any claim; an Adjuster only claims assigned to them.
- Otherwise 403 with the contract's wording: "Claim CLM-… is assigned to another adjuster.", or "…is not assigned to you." for an unassigned (New) claim. This follows my earlier decision to use 403 with a clear message rather than 404.
- `CaseloadScope(user)` returns the adjuster ID a caseload query must be restricted to (null for a Supervisor). The service passes it to the repository, so **repositories never decide visibility**: the rule lives in one place in the service layer.
- `ClaimErrors` holds the claim error titles and details from the contract. The claim service and repository use these in step 6.

**Verified:** `dotnet build` (0 warnings), `dotnet test` 128/128. Access tests cover own claim, another adjuster's claim (exact 403 title/detail), unassigned claim, supervisor on assigned and unassigned, caseload scope and the 404 error kind.

---

## 2026-12-07 02:05 — Folder structure: organise by layer

**I asked:** Should mappers sit in one place, or with their feature (repository, service and mapper together per domain)?

**AI proposed:** Feature folders (`Features/Claims/` holding controller, service, repository interface, mapper and DTOs). A change to one feature stays in one folder, mappers are feature-specific, and it matches the original CLAUDE.md §4 layout. I first picked that, then reconsidered.

**I decided:** **Overrode AI.** Organise by layer: all controllers in `Controllers/`, services in `Services/`, repositories in `Repositories/`, plus `Mappers/` and `Dtos/`. Each interface and implementation goes in its own file.

**Why:** Each layer sits in one place, so the controller → service → repository separation is visible at a glance, and it's easy to check that no controller touches a repository.

**AI did:**
- Moved the committed auth and claim-access code to `Controllers/`, `Services/` and `Dtos/`.
- Split `IAuthService` and `ITokenService` (+ `IssuedToken`) into their own files.
- Removed `Features/`.
- Updated CLAUDE.md §4 (tree, layer table, rule).
- Repository implementations now live in `Repositories/` with their interfaces, not under `Infrastructure/`. `Infrastructure/` keeps the DbContext, migrations, seed and outside-system adapters.

**Verified:** `dotnet build` (0 warnings), `dotnet test` 128/128. No behaviour change.

---

## 2026-12-07 02:25 — Seed fix: adjuster rotation

**AI mistake caught during review:** While checking the caseload API, Priya's claims were only UnderReview/Approved/Settled, with nothing overdue or awaiting info. The seed picked the adjuster with `i % count`. Claims in one market are every 6th index, so for a two-adjuster market that index is always even, and one adjuster got every claim in it. Now it rotates on `i / 6`. Each adjuster gets 4–5 statuses, and most have overdue claims, which is what the adjuster demo needs.

**Verified:** reseeded; per-adjuster distribution checked in psql (8–10 claims each, 0–3 overdue, 4–5 statuses).

---

## 2026-12-07 02:30 — Step 6a: claims read side (caseload, summary, detail)

**Asked:** Build step 6 (claims list, summary, detail, PUT, transitions, assign). Committed in two parts: read side, then write side.

**AI did / proposed:**
- Layers: `ClaimsController` (pass-through) → `IClaimService`/`ClaimService` → `IClaimRepository`/`ClaimRepository` plus `IPolicyService` (outside system; `SeededPolicyService` in Infrastructure reads the seeded policies). `ClaimMapper` in `Mappers/`, DTOs in `Dtos/`, repository read models in `Repositories/ClaimReadModels.cs`.
- **Visibility is decided in the service:** it builds a `ClaimScope` (adjuster → own claims; supervisor → all, or `assignedTo=<id>|unassigned`), and the repository only applies it. `assignedTo` is ignored for adjusters, as the contract says.
- Caseload: filter, sort and page run in PostgreSQL with one projection.
  - `priority` sorts by severity (CASE expression), not alphabetically.
  - Ties are broken by claim number for stable paging.
  - Closed claims are hidden unless the status filter includes `Closed`.
  - Search is case-insensitive `ILIKE` with wildcards escaped, so `%` matches literally.
  - `unreadMessageCount` and `lastActivityAt` come from subqueries over child tables, never from columns on the claim (CLAUDE.md §6).
- **Summary:** aggregated in memory over a narrow projection (status, due date, unread count). It's simpler than one conditional-aggregate SQL query and fine for a caseload of hundreds; a SQL aggregate is the upgrade if supervisors' "all claims" grows large.
- Computed flags (`isSlaOverdue`, `daysOpen`, due within 48h, awaiting adjuster, editable) live in `Domain/ClaimRules.cs`. The repository's SQL filter for `slaOverdue` uses the same definition (commented to keep them in step).
- **Detail:** 404 → 403 (contract wording) → 200 with `ETag: "<xmin>"` = `version`. `allowedTransitions` = state machine targets; anyone who passes the access check may perform them (contract §2).
- `ClaimId` is added to the log scope on claim endpoints (action filter), next to TraceId and UserId.

**AI mistake caught during review:** Query-string validation keys were PascalCase (`PageSize`, `Status`). The step-5 camelCase fix only covers JSON bodies, so the query properties now carry `[FromQuery(Name = "…")]`.

**Verified:**
- `dotnet build` (0 warnings), `dotnet test` 128/128.
- Adjuster caseload: only own claims, closed hidden unless requested, default SLA sort, `-priority` severity order, escaped search.
- Errors: `pageSize=101`, bad sort, bad enum and bad `assignedTo` → 400 with camelCase keys; no token → 401.
- Summary counts match psql (supervisor: 35 open, 8 overdue, 2 due in 48h, 10 unread).
- Detail: own → 200 + ETag; another adjuster's → 403 with the exact message; supervisor → 200; unknown → 404. ClaimId and UserId in log scope.

---

## 2026-12-07 03:30 — Step 6b: claims write side (edit, transitions, assign)

**Asked:** Finish step 6: `PUT /claims/{id}`, `POST /claims/{id}/transitions`, `POST /claims/{id}/assign`.

**AI did / proposed:**
- One loading path for every write, `ClaimService.LoadForChangeAsync`, checked in this order: 404 (no claim) → 403 (not yours, contract wording) → 409 (stale version, with `currentVersion`). A user who can't see the claim never learns its version.
- **Concurrency in two layers:** the service compares `If-Match` with the loaded `xmin` (cheap, clear 409). EF's `xmin` token catches a race between load and save (`DbUpdateConcurrencyException` → the same 409).
- `If-Match` is parsed in `ApiControllerBase.ReadIfMatchVersion` because it's an HTTP concern: missing → 428, malformed → 400, `W/` and quotes are accepted.
- Each change and its `ClaimActivity` are saved with **one** `SaveChangesAsync`, so they share a transaction (CLAUDE.md §5).
- PUT behaves as a full replacement of the editable set:
  - Type-specific fields are validated against `lossType`.
  - The loss date can't be in the future, and money allows at most 2 decimal places.
  - Empty optional strings become `null`.
  - A PUT with no changes writes nothing and keeps the version, so it can't cause false 409s.
  - `ClaimUpdated` lists the changed fields by camelCase name, never their values.
- Transitions go through `ClaimStateMachine.Validate`, with the coverage limit from `IPolicyService`. An invalid transition returns 422 with an `allowedTransitions` extension so the UI can recover. `→ Closed` sets `closedAt`.
- Assign checks the following:
  - The supervisor role, through both the attribute and the service.
  - The target is a real user in the `Adjuster` role (role join in the new `IAdjusterRepository`) and covers the claim's market.
  - A Closed claim returns 422.
  - Assigning to the same adjuster is a no-op.
  - The activity records the previous adjuster.
- Contract: made the concrete rules explicit (If-Match outcomes, PUT validation, the no-op PUT, 2-decimal amounts, same-adjuster assign).

**AI mistakes caught during review:**
- The first assign version accepted any user ID, including a supervisor's, as the target. Added the role join, so a non-adjuster gets a 400.
- Log scopes built from dictionaries printed the type name in the JSON console. Switched to template scopes (`"ClaimId:{ClaimId}"`).

**Verified:**
- `dotnet build` (0 warnings), `dotnet test` 128/128.
- End-to-end script: 28/28 checks.
  - 428 / 400 / 409 for If-Match.
  - PUT validation and the no-op PUT.
  - 422 with `allowedTransitions`; reason and approvedAmount rules.
  - The full Approved → Settled → Closed flow; a PUT on a Settled claim returns 422.
  - 403 for another adjuster's claim and for an adjuster calling assign.
  - Assign: market, unknown ID and supervisor ID → 400; New → Assigned; reassign.
- Activities checked in psql. Logs carry IDs only, with no names, emails or note text.

**Known gap:** `ClaimDetailDto` JSON property order puts the detail-only fields first (cosmetic). Integration tests are still "if time allows".

---

## 2026-12-07 03:45 — ClaimDetail JSON property order

**Asked:** Fix the known gap: in the claim detail JSON, the detail-only fields came before the list fields.
**AI proposed:** System.Text.Json writes a derived type's own properties before inherited ones. Add `[JsonPropertyOrder(1)]` to the detail-only properties of `ClaimDetailDto`, so the inherited list fields (order 0) come first. The alternative was to stop inheriting and duplicate the list fields, which is more code to keep in step.
**I decided:** Use the attribute. No contract change; the JSON now follows the contract §4 order.
**Verified:** `GET /claims/{id}` keys are now in contract order: `id` … `lastActivityAt`, then `lossDate` … `version`.

---

## 2026-12-07 13:20 — Step 7: notes, documents, repairer messages, reference data

**Asked:** Build step 7: activities/notes, documents, messages (with the dev inbound endpoint) and reference data.

**AI did / proposed:**
- Same layering as claims: `Activities`, `Documents`, `Messages` and `Reference` controllers (pass-through) → `I<X>Service` → `I<X>Repository`. Outside systems sit behind interfaces: `IFileStorage` (`LocalFileStorage`, under the git-ignored `storage/documents`) and `IRepairerGateway` (`FakeRepairerGateway`).
- Every child endpoint goes through one shared check, `ClaimAccess.LoadAccessibleAsync`: 404 → 403, the same order and wording as the claim endpoints, over a small `ClaimAccessRow` projection.
- **Child writes never touch the claim row.** Notes, documents, messages and mark-read only insert or update child rows, so the claim's `xmin` doesn't change and a concurrent editor gets no false 409 (CLAUDE.md §6). Verified: the version stayed the same across every child write. Each insert and its activity share one `SaveChangesAsync`.
- **Documents:**
  - The size, the allow-list and the extension must agree with the declared content type.
  - **Added a file-signature check** (the first bytes must be a real PDF, JPEG or PNG). It's a few lines; without it a renamed executable passes the extension and content-type checks.
  - Files are stored under a GUID "N" name. `LocalFileStorage` refuses any other name, as defence in depth.
  - The original name has its path removed and is kept as metadata only.
  - If the metadata save fails, the stored file is deleted.
  - Downloads send `Content-Disposition: attachment` and `X-Content-Type-Options: nosniff`.
  - A document ID looked up through the wrong claim returns 404.
- **Messages:** the repairer must work in the claim's market, and Closed claims return 422. The gateway is called before the save, so "Sent" is never stored for an undelivered message. The remaining risk (a duplicate if the save fails after delivery) is noted in FUTURE §3; an outbox fixes it. Mark-read is a single `ExecuteUpdate` on the message rows.
- **Reference:** `GET /repairers` is open to any authenticated user, with an optional market filter. `GET /adjusters` is supervisor-only (attribute plus service check). `openClaimCount` counts claims that aren't Closed.

**I decided:** **Cut the Development-only inbound endpoint** (`POST /dev/claims/{id}/messages/inbound`). **Overrode AI:** I had proposed a `[DevelopmentOnly]` controller attribute plus a controller-discovery hook to keep the route out of other environments. It's extra plumbing for a demo helper, and it's on HANDOFF's cut list. The seed already contains unread inbound messages, so the unread counts and mark-read still demo.
- Contract: removed §5.5 inbound and added it to §6 "not in v1". FUTURE §3 and HANDOFF step 7 updated. The request DTO is renamed `SendMessageRequest`.

**AI mistake caught during review:** I expected a body over the ~11 MB request cap to return 413. In fact MVC form binding refuses it before buffering and returns a 400 ValidationProblemDetails, which matches the contract ("400 for a bad type or size"). The comment and the test expectation were corrected, not the behaviour.

**AI mistake caught before pushing:** The `.gitignore` rule `backend/**/storage/` (for uploaded files) also matched the `Infrastructure/Storage/` source folder, because macOS git ignores case. So `LocalFileStorage.cs` was left out of the first commit. The rule is now anchored to the uploads folder, the file is committed, and uploaded files are still ignored (checked with `git check-ignore`).

**Process note:** At the user's request, files are now created and edited with the editor tools (reviewable diffs), not bash heredocs.

**Verified:**
- `dotnet build` (0 warnings), `dotnet test` 128/128.
- End-to-end script: 44/44 checks.
  - Timeline order and 403/404; note trimming and 400s.
  - PDF/PNG upload, Location, download bytes and headers.
  - Bad signature, mismatched extension, disallowed type, empty file, >10 MB and over-cap → 400; missing parts → camelCase 400.
  - Closed → 422; cross-claim download → 404; GUID-only stored names.
  - Message market/unknown/blank/length checks; mark-read → unread 0.
  - Claim version unchanged; repairers filter; adjusters 200/403; dev route 404.
- Logs: IDs, types and sizes only. No note text, file names, message bodies or emails.

**Known gap:** No integration tests yet (CLAUDE.md §12 "if time allows").

---

## 2026-12-07 13:30 — API docs UI: Scalar → Swagger UI, plus bearer auth in OpenAPI

**Asked:** I couldn't find Swagger, then asked why Scalar had been chosen over Swagger.
**AI explained:**
- In step 2 the AI picked Scalar on its own (CLAUDE.md §3 allows either). Reason: it works directly with the built-in OpenAPI document, and Swashbuckle risks a second document generator.
- Swagger UI's advantage: everyone knows it and looks at `/swagger` first.
- Either way, the document lacked a bearer security scheme, so neither UI could send the token without adding the header by hand.

**I decided:** **Overrode AI:** switch to Swagger UI.
**Why:** It's the familiar tool for reviewers and assessors, and the switch costs minutes.

**Done:**
- **Dependency change (§0.4):** removed `Scalar.AspNetCore`; added `Swashbuckle.AspNetCore.SwaggerUI` 11.0.1. It's the **UI-only** package, so the document still comes from the built-in `Microsoft.AspNetCore.OpenApi` (one pipeline, no Swashbuckle generator).
- Swagger UI is served at `/swagger` in Development only. It's middleware (static files), not an endpoint, so it sits **before** authorization; otherwise the fallback policy answers 401, which is why `/swagger` was a 401 rather than a 404 before.
- `Common/OpenApi/BearerSecurityTransformer` declares the JWT bearer scheme and adds a security requirement to every operation except `[AllowAnonymous]` ones. Result: an Authorize button, and login shows no lock (17 operations locked).
- README: a new "API documentation" section with the URL and the Authorize steps. No API contract change.

**Verified:**
- `dotnet build` (0 warnings), `dotnet test` 128/128.
- `/swagger` → Swagger UI, `/openapi/v1.json` → 200 with the `Bearer` scheme, `/scalar/v1` gone.
- In the browser: logged in as a seed adjuster, used Authorize, and `GET /auth/me` → 200 with the `Authorization` header sent.

---

## 2026-12-07 13:50 — Swagger: enum values, parameter labels, no leaked internal comments

**Asked:** In Swagger, `market` on GET /repairers showed as an integer, so how would anyone know the options? Add text above fields and a clear placeholder for GUIDs.

**AI found:** A real docs bug. The built-in OpenAPI generator reads the minimal-API JSON options, not the MVC ones that carry `JsonStringEnumConverter`. So every enum was documented as an integer, although the API reads and writes strings (CLAUDE.md §6).

**AI proposed / did:**
- `ConfigureHttpJsonOptions` with the string enum converter, plus `EnumSchemaTransformer` to mark enum schemas `type: string`. Swagger now shows a dropdown of values (UK, IE, IN…) instead of "integer" or "any".
- Turned on XML doc comments for OpenAPI (`GenerateDocumentationFile`, CS1591 off; built-in, no new package).
- For parameter text, the AI first added `<param>` XML docs on every action. **I stopped it:** the same "Claim ID" text repeated on about 13 actions. Options offered: per-action XML, one central transformer, fixed seed GUIDs for working examples, or description only. **I decided:** a central transformer, `Common/OpenApi/ParameterDocsTransformer`: one table of parameter name → label.
- **Overrode AI:** the AI's labels were long ("Copy an `id` from GET /api/v1/claims…") and pre-filled example GUIDs. Too much information. Labels are now short type hints ("Claim ID (GUID)"), with no example values, so nothing is pre-filled. Body GUID fields (`repairerId`, `adjusterId`) also dropped their example GUIDs.
- Swagger UI always uses the parameter *name* as the in-box placeholder; it isn't configurable without injecting custom JavaScript. Not done.

**AI mistake caught during review:** Turning on XML docs exposed internal developer notes as public API descriptions:
- `Priority` "declared in severity order…";
- `LoginRequest` "DTOs are classes so validation keys…";
- the `ClaimDetailDto` JsonPropertyOrder note;
- a garbled `<see cref>` on `ActivityDto`.

The generator also copied the upload form's `category` comment onto the whole request body. Fixes: the technical notes became `//` comments, and the XML summaries were rewritten for API users. Upload field guidance moved to the action's remarks.

**Found, not fixed here:** one seeded claim (Settled) has a `MessageReceived` activity dated ~3 hours in the future, so it sorts above anything added "now". This made 2 end-to-end checks fail on a re-run (the test picks a different claim each run). It's a seed-data bug, not an API bug; to be fixed in the seeder.

**Verified:** `dotnet build` (0 warnings), `dotnet test` 128/128. OpenAPI: every parameter has a label, no parameter has an example, all enums are `type: string` with values. In the browser: `market` dropdown; `id` shows "Claim ID (GUID)" with an empty input. No contract change.

---

## 2026-12-07 13:55 — Seed fix: no future-dated repairer messages

**Asked:** Fix the seed bug found in the previous entry.
**AI found:** `AddHistory` spreads the status timeline between `reportedAt` and an `end` that is always at least an hour before seed time. But the repairer conversation used fixed offsets (sent = step 2 + 2 h, reply + 20 h, read + 3 h). On recently reported claims that went past seed time, and it could also land after a later status change. This is an **AI mistake from step 3**: the seed fix then checked statuses and adjuster rotation, not timestamps.
**I decided:** Place the conversation inside the gap between timeline steps 2 and 3 (sent at 20 %, reply at 60 %, read at 80 % of the gap). It now always comes after Under Review and before the next status change, and never after seed time. Unread counts are unchanged (10 unread inbound, none on closed claims).
**Verified:**
- Reseeded the dev DB (README command); test uploads cleared.
- psql: 0 activities or messages in the future, 0 conversations after a later status change.
- `dotnet test` 128/128.
- Step 7 end-to-end script run twice on different claims: 42/42 each. The 2 "Closed → 422" checks were skipped because, after the reseed, the test adjuster has no Closed claim; they passed before.

---

## 2026-12-07 19:36 — Session token moves to an HttpOnly cookie

**Asked:** While starting the Angular auth service, the AI wrote it to keep the JWT in memory plus sessionStorage, as CLAUDE.md §8 said. I rejected that: "can we use HttpOnly cookies? sessionStorage is not safe."
**AI proposed:** Agreed. Any XSS can read sessionStorage and steal the token. Options: (a) keep sessionStorage, (b) memory only (safer, but a page refresh signs you out), (c) HttpOnly cookie (recommended).
**AI pushed back on:** Nothing on the choice. It flagged the cost: a cookie is sent automatically, so CSRF must be handled. `SameSite=Strict` covers it here, because localhost:4200 and localhost:5080 are the same site and the API is never called cross-site. It also noted that logout only clears the cookie; the JWT stays valid until it expires (no revocation list; out of scope).
**I decided:** HttpOnly cookie. **Overrode** the earlier §8 rule (memory + sessionStorage).
- Login sets `pv_access` (HttpOnly, SameSite=Strict, Path=/api, expires with the token). `Secure` comes from `Jwt:CookieSecure`: true by default, false only in `appsettings.Development.json` (the dev API is plain HTTP).
- The token is removed from the login response body: `{ expiresAt, user }`.
- The JWT handler reads the cookie when there is no `Authorization` header, so the header still works for tests and curl.
- New `POST /auth/logout` (anonymous, 204) clears the cookie. CORS allows credentials (origin list stays explicit).
- Swagger UI: the Authorize button and `BearerSecurityTransformer` are removed. Logging in from Swagger sets the cookie, and later calls send it.
- Frontend (next commit): no token in JS at all; requests use `withCredentials`; the app calls `GET /auth/me` on start-up to restore the session.
**Why:** The token is the most sensitive thing the browser holds. HttpOnly takes it out of reach of scripts, at almost no cost here.
**Contract / rules:** contract §1 Auth row and §5.1 (login body, cookie, logout, `/me` on start-up); CLAUDE.md §8 and §9 (interceptor); README Swagger steps.
**Verified:**
- `dotnet build` (0 warnings), `dotnet test` 128/128.
- curl:
  - login → 200; `Set-Cookie: pv_access=…; path=/api; samesite=strict; httponly`; body keys `expiresAt`, `user` only;
  - `/me` with cookie only → 200; without → 401; logout → 204 with an expired cookie; `/me` after logout → 401;
  - preflight from `http://localhost:4200` → `Access-Control-Allow-Credentials: true`.
**Known gaps:** no server-side revocation on logout (token valid until expiry); scratch end-to-end scripts still read `accessToken` from the body and need updating if re-run.

---

## 2026-12-07 19:44 — Step 8: Angular app, theme, cookie session and login

**Asked:** Start step 8 using the Chubb-style palette (black, white, cyan #01C1D6, deep blue #150F96), with reusable components and CSS variables instead of hard-coded values.
**AI proposed:**
- Scaffold with `npx @angular/cli@latest` (not the old global CLI 17): Angular 22.3, standalone, zoneless, Vitest. TypeScript 6 makes `strict` the default; the AI added `"strict": true` and `strictTemplates` explicitly so the rule in §3 is visible in the file.
- **New dependencies:** `@angular/material` + `@angular/cdk` 22.3 (the UI kit named in CLAUDE.md §3; added with `ng add`, which also adds Roboto and Material Symbols fonts). No others.
- Design tokens: `src/styles/_tokens.scss` is the **only** file with raw colours, spacing, radii and type sizes (`--pv-*`). Material's M3 theme is mapped onto them with `mat.theme-overrides`, and component styles use `var(--pv-…)` only (checked: no hex values under `src/app`).
- Reusable pieces in `shared/components/`: `pv-error-banner` (friendly message + "Reference: <traceId>"), `pv-brand-mark`, `pv-page-header`. Layout in `core/layout/app-shell` (black toolbar, cyan stripe, user and role, Sign out).
- Login page: Reactive Form mirroring the backend limits (email required/valid/≤254, password required/≤200), sign-out and session-expired notices, `returnUrl` kept safe from open redirects (`safeReturnUrl`, unit-tested).
- Cookie session in the UI: no token in JS; a credentials interceptor sends `withCredentials` to our API only; `GET /auth/me` runs in an app initializer before the first guard; a timer signs out at `expiresAt`; any 401 outside `/auth` ends the session with `returnUrl`.
- Component prefix changed from `app` to `pv`.
**AI pushed back on:** using the cyan for text or focus. It is ~2:1 on white, below WCAG (4.5:1 text, 3:1 UI). Cyan is decoration only (stripes, brand bar, role label on the black toolbar). The focus ring is a deep-blue inner ring plus a cyan outer ring. Brand name only ("ProtectYou"), no Chubb name or logo.
**I decided:** Accepted.
**AI mistakes caught during review (in the browser):**
- The Sign out button was black on the black toolbar: overriding the button token had no effect inside `mat-toolbar`. Fixed by setting Material's toolbar tokens (`--mat-toolbar-container-*`), which the toolbar passes to its buttons.
- A wrong password showed "Your session has ended": the API puts "Invalid email or password." in the ProblemDetails `title`, not `detail`. `ApiError` now uses `detail ?? title` for 401.
- Clearing the password after a failed login made the field show "Enter your password" at once (the form counts as submitted). The password is now kept.
- The global focus ring doubled up inside Material's outlined fields; it is now off there (the field outline shows focus).
**Verified:**
- `ng build` (lazy chunks for login, shell, caseload) and `ng test` 8/8.
- Browser at localhost:4200: `/caseload` signed out → login with `returnUrl`; sign in as an adjuster → caseload with name and role; reload keeps the session (cookie + `/auth/me`); `document.cookie` does not show `pv_access`, web storage is empty; Sign out → login with "You have signed out"; wrong password → server message with trace reference.
**Time box:** step 8 took longer than planned because of the cookie switch; the caseload page is a placeholder until step 9.

---

## 2026-12-07 20:23 — Step 9: caseload page

**Asked:** Start step 9.
**AI proposed:**
- `ClaimsApi` (list, summary) and `ReferenceApi` (adjusters, repairers); models typed from contract §3–§5.2, with enum values as `const` arrays for the filter options.
- **All page state in the URL query** (filters, sort, page, page size), so refresh, the back button and shared links keep the view. `parseCaseloadQuery` drops unknown values so a hand-edited URL can't cause a 400. `assignedTo` is only read for supervisors. Unit-tested.
- Data loaded with `rxResource`. The previous page stays on screen while the next loads (no empty flash). Errors use the shared error banner with Try again.
- Six summary tiles. Two of them are quick filters because they match one filter exactly: "SLA overdue" → `slaOverdue=true`, "Awaiting info" → `status=AwaitingInfo`. "Awaiting me" stays display-only: its definition includes "has unread messages", which no list filter expresses. Copying the rule into the UI would put a business rule in a component (§9).
- New reusable components: `pv-tag` (tones mapped to tokens), `pv-status-tag`, `pv-priority-tag`, `pv-stat-tile`. Pipes: `enumLabel` ("UnderReview" → "Under review") and `money` (locale formatting of `{ amount, currency }`). The status-to-colour map is presentation only.
- Filter bar as its own component in the feature folder. Search is debounced (300 ms).
- Supervisor extras: Adjuster column and an adjuster filter (All / Unassigned / each adjuster with open count, from `GET /adjusters`). Adjusters never call that endpoint.
**I asked (mid-step):** "Can we write a separate CSS file instead of inline? Can the template be a separate file? Does it really need another file?"
**AI answered:** Not required by Angular; it's a convention. Recommended: styles always in a `.scss` file; templates in `.html` unless a single line (a one-line `<pv-tag>` doesn't earn its own file).
**I decided:** Accepted. Rule added to CLAUDE.md §9. The step-8 components (error banner, brand mark, page header, app shell, root) were converted in this commit.
**Verified:**
- `ng build`; `ng test` 17/17.
- Browser as adjuster (Liam): 6 own claims, summary counts; "Awaiting info" tile filters to 3 and shows pressed; priority sort.
- Browser as supervisor (Sarah):
  - 35 open with the Adjuster column;
  - search "clarke" → 3;
  - SLA overdue toggle with `-priority` sort;
  - Unassigned → 5 New claims;
  - `pageSize=10&page=2` → "11 – 20 of 35".
- Fixed after review: long claim numbers wrapped in narrow columns.
**Known gaps:** claim links go to `/claims/{id}`, which arrives in step 10 (it redirects to the caseload until then). No contract change.

---

## 2026-12-07 20:35 — Caseload: summary vs table counts

**Asked:** (screenshot) With IN + Motor + Unassigned, the tiles showed 5 open but the table was empty: "summary and table not matching". Also, the Adjuster dropdown wrapped names onto three lines.
**AI explained:** By contract §5.2, the summary counts all claims the user can see and applies only `assignedTo`; the table applies every filter. Options:
- (a) keep the summary as an overview and say so on screen;
- (b) make the summary accept the list's filters (contract + backend change). Then the quick-filter tiles would count inside their own filter (with Overdue on, "Open" would show only overdue claims).
**I decided:** (a), the AI's recommendation.
- An "Overview" heading with the hint "Follows the Adjuster filter only; other filters don't change these counts" (adjusters: "All your claims; …").
- A results line above the table: "N claims match your filters".
- Dropdowns now size to their longest option (`MAT_SELECT_CONFIG` `panelWidth: null`, app-wide).
**Why:** Stable overview counts are what a caseload needs, and two tiles are quick filters. Labelling fixes the confusion without a contract change.
**Verified:** browser with the same URL: hint and "0 claims match your filters" shown; Adjuster options on one line; `ng build`, `ng test` 17/17.

**Follow-up (user caught it):** the summary was still refetched on every filter, sort or page change. **AI mistake:** its resource params were `() => ({ assignedTo: this.query().assignedTo })`. That builds a new object on every query change, so the resource saw new params each time, even with `assignedTo` unchanged. Fix: a `computed` string for `assignedTo` (signals notify only when the value changes); the summary params read that. Verified in the network log: load → list + summary; sort → list only; SLA overdue toggle → list only.

---

## 2026-12-07 21:02 — Step 10: claim detail page

**Asked:** Start step 10.
**AI proposed:**
- **Page store** (`ClaimDetailStore`, provided by the page): holds the claim and its version; the header, form, dialogs and tabs share it. Writes send `If-Match` with the version on screen. On 409 the store reloads the claim and passes the error on. A `changes` counter reloads the timeline and lists after any write.
- **Header:**
  - The "Change status" menu lists exactly `allowedTransitions` (§9), so New shows no menu (New → Assigned is assign-only).
  - "Assign/Reassign" is shown to supervisors only (cosmetic; the API enforces it).
- **Details form:** validation mirrors `UpdateClaimRequest` (lengths, required registration/address by loss type, no future loss date, 2 decimal places). Server 400 field errors are shown on the matching fields.
- **Dialogs:**
  - **Transition dialog:** asks for a reason (AwaitingInfo/Declined) or an approved amount (Approved; > 0, ≤ coverage limit, 2 dp).
  - **Assign dialog:** lists only adjusters covering the claim's market.
  - Both stay open on errors, so nothing typed is lost.
  - These rules sit in one file, `claim-form-rules.ts`, marked as copies for form feedback only.
- **Policy card:** policy snapshot, loss-date-not-covered warning, amounts, and net payable = approved − excess (display only; the AI also floors it at 0).
- **Tabs (lazy):**
  - **Timeline:** add a note.
  - **Documents:** upload with client checks mirroring the API (type, extension, 10 MB); download via an authenticated Blob so errors show in the UI, not as raw JSON.
  - **Messages:** chat-style thread; repairers from the claim's market; opening the tab marks replies read and refreshes the unread badge.
- New shared pieces: `pv-section-card`, `fileSize` pipe. One API service per resource: `ActivitiesApi`, `DocumentsApi`, `MessagesApi`.
**AI mistakes caught during browser testing:**
- **Endless reload loop:** the page effect called `store.load(id)`, which reads the claim signal, so every loaded claim re-ran the effect (thousands of GETs). It also hid the 409 test: the form always had the newest version. Fixed with `untracked`; verified 1 GET per page load.
- **Stale fields after a conflict:** on 409 the form kept *all* its values, so the user's untouched Priority still showed the old value, and a second save would have quietly undone the other user's change. Now the form loads the latest claim and re-applies only the fields the user changed. The banner names them ("Your changes (estimated amount) are kept…").
- **Native form submit:** the note, upload and assign forms used a bare `<form>` with standalone controls. `(ngSubmit)` was not Angular's, so the browser submitted and reloaded the page (lost text, jump to top). All forms now bind a `FormGroup`. `resetForm()` after success stops the emptied box showing as an error.
- **Bundle budget:** the app-wide `MAT_SELECT_CONFIG` from the previous fix pulled Material select/overlay into the initial bundle (611 kB > 500 kB budget). Replaced with `panelWidth=""` on the two adjuster dropdowns (now 495 kB).
- **Generic upload error:** a fake PNG showed "Some fields need attention." 400s without `detail` now show the server's first field message.
- **Process slip:** the AI used `sed` once to edit a template, against the "edit files with editor tools" preference. The change was correct; noted.
**Verified (browser, Sarah = supervisor, Priya = adjuster):**
- Edit and save.
- Stale save (Rahul changed priority via curl in between) → conflict banner; Rahul's priority shown; my estimate kept; saved again.
- Approve: over the coverage limit blocked; SGD 45,000 approved; net payable 43,300.
- Note added and shown first in the timeline.
- PNG uploaded and downloaded (same 70 bytes).
- `.txt` rejected on the client; fake PNG rejected by the server with its message.
- Messages: "New" label, badge cleared, message sent.
- Assign New claim → Assigned with a timeline entry.
- Priya opening Liam's claim → "Claim CLM-UK-2026-000341 is assigned to another adjuster." with a reference.
- `ng build` (initial 495 kB), `ng test` 29/29.
**Known gaps:**
- No "unsaved changes" guard when leaving the page.
- The Back link always goes to `/caseload`, so caseload filters are not restored.
- No contract change.

## 2026-12-07 21:13 — Approved amount vs net payable
**Asked:** looking at the policy card (Estimated £4,544, Approved £4,089.60, Net payable £3,839.60), shouldn't "approved" be the net payable?
**AI proposed:** keep the usual insurance model: approved = the agreed loss **before** excess; net payable = approved − excess (display only, contract §4). The label "Approved" doesn't say that, so an adjuster could enter the net figure and the excess would be deducted twice. Options: (a) clearer labels; (b) labels plus a `netPayable` field from the API so the browser does no money arithmetic (contract change); (c) make approved mean net payable (simpler, but the coverage-limit check and the timeline would no longer describe the agreed loss).
**AI pushed back on:** option (c).
**I decided:** (a) clearer labels only. The policy card shows "Approved loss (before excess)". The approve dialog field is "Approved loss (before excess)", with the hint "The £X excess is deducted from this. Coverage limit: £Y". No contract or backend change.
**Why:** the model is right; only the wording was ambiguous. Moving net payable to the API isn't worth a contract change inside the time box.

## 2026-12-07 21:22 — Step 11: README and Definition of Done check
**Asked:** step 11: README run instructions, journal update, final check against the Definition of Done.
**AI proposed:**
- README: prerequisites; three commands (`docker compose up -d`, `dotnet run --project backend/src/ClaimsWorkbench.Api`, `npm install && npm start`); the fixed ports and where to change them (CORS origin + `API_BASE_URL`); a short "Try it" walkthrough per role, including how to see a 409; test commands; session and secret notes (cookie, dev-only key, `Jwt__SigningKey` / `ConnectionStrings__Claims` outside Development, `CookieSecure`).
- HANDOFF: mark steps 1–11 done, close the commit-author item (all commits are the developer's), list the known gaps.
- FUTURE §6: the old "move to httpOnly cookie auth" item is done, so replace it with refresh tokens and server-side revocation (logout only clears the cookie today).
**AI mistakes caught during review:**
- The first README draft named the connection string `ConnectionStrings:ClaimsDb`; it is `ConnectionStrings:Claims`. Fixed after checking `appsettings.json`.
- The AI checked that `dotnet run --project …` works **from the repo root** (settings load from the project folder): started a second API on port 5099 → `/health` Healthy, login 200, then stopped it.
**Definition of Done (CLAUDE.md §13):**
- ✅ Runs from the README: commands checked as above. The database was already running; the frontend start was checked through the running dev server.
- ✅ Adjuster caseload: only their claims, overview counts, filters (verified in step 9 as Liam and Priya).
- ✅ Claim detail: edit details, change status, add note, upload/download, message a repairer (verified in step 10).
- ✅ Supervisor: sees all claims, assign/reassign (verified in steps 9–10 as Sarah).
- ✅ Stale edit → 409 handled in the UI (verified in step 10 with a concurrent curl edit).
- ✅ State machine tests pass: `dotnet test` 128/128; `ng test` 29/29; `ng build` passes (initial bundle under the 500 kB budget).
- ✅ README, contract, FUTURE and journal up to date (no stale token/sessionStorage references found).
**Not done (optional per §12):** integration tests for 403 (other adjuster's claim, adjuster assigning) and 409 (stale `If-Match`). These were checked by hand only.
**I decided:** accept the README and docs as above.

---

## 2026-12-07 21:35 — Final review against the brief

**Asked:** Review the repository against the assessment brief and rubric before submitting: what is missing, and what would cost marks?

**AI found:**
- The README covered how to run the app but not two things the brief says it **must** include: key design decisions, and known gaps with what I would tackle next. The decisions existed only in this journal and the gaps only in `HANDOFF.md` and `docs/FUTURE.md`.
- One guiding question, outstanding liability exposure, was not addressed anywhere in the code or docs.
- This journal's header still said "Time box: 4 hours", and didn't explain why some commit times are later than the journal entries for the same steps.
- Suggested naming approval authority limits as a gap: today any adjuster can approve up to the policy coverage limit.

**I decided:**
- Added **Key design decisions** and **Known gaps and what I would tackle next** to the README, each decision with the alternative I rejected.
- Exposure: **documented the design instead of building it** (README and `docs/FUTURE.md` §9). Per claim: estimate less excess while undecided, approved less excess until settled. Totals per currency, never summed across markets. **Why not build it:** I'm at the time cap, and the definition (estimate vs reserve, treatment of excess) is a business decision I'd agree with claims finance first.
- Corrected the journal header to the real time spent and explained the commit times.
- Not done: separate ADR files (the decision tables in this journal serve that purpose) and the 403/409 integration tests (first item under "next" in the README).
