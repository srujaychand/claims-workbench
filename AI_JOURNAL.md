# AI Working Journal

A running log of how AI (Claude) was used while building the Claims Workbench: what I asked, what the AI proposed, where it pushed back, and what **I** decided and why. Entries where I overrode the AI are marked **Overrode AI**.

Times are IST (UTC+05:30). Time box: 4 hours.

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
