# Handoff: design session → build in Claude Code

The design phase happened in a Claude chat session (22:28–23:35 IST, 2026-12-06). This file brings a fresh Claude Code session up to speed. **Read it together with `CLAUDE.md`** (binding rules), `docs/api-contract.md` (the contract) and `AI_JOURNAL.md` (every decision and why).

---

## Where we are

- ✅ Domain model, scope, sync/async, service boundaries, contract ownership decided
- ✅ `CLAUDE.md`, `docs/api-contract.md`, `docs/FUTURE.md`, `AI_JOURNAL.md` written and committed
- ✅ Logging and tracing rules decided (`CLAUDE.md` §8a)
- ✅ Build plan steps 1–11 done: backend API, Angular frontend, README run instructions (2026-12-07)
- ✅ Definition of Done (`CLAUDE.md` §13) checked; see the last journal entry
- ⬜ Optional, not done: integration tests for 403 / 409 (`CLAUDE.md` §12 "if time allows"); these paths were checked by hand with curl and in the browser

## Key decisions at a glance (details in the journal)

| Topic | Decision |
|---|---|
| Architecture | One ASP.NET Core API, modular monolith, no broker, no background workers |
| Database | PostgreSQL 17 via Docker Compose; `xmin` as concurrency token |
| Motor vs property | Single `Claim` table + `LossType` + nullable type-specific fields |
| Auth | ASP.NET Core Identity + JWT; roles Adjuster / Supervisor; adjusters only touch their own claims |
| Another adjuster's claim | `403` with a clear message (user override of AI's 404 suggestion) |
| Editing | `PUT` with the full editable set; status/assignee/approved amount never via PUT |
| Status | Server-side state machine; `allowedTransitions` in responses |
| Approved amount | Set only by the `→ Approved` transition; ≤ coverage limit |
| Repairer messages | Synchronous (user override of AI's outbox suggestion) |
| Notifications, reporting | Deferred to `docs/FUTURE.md` |
| Logging | Built-in JSON console logging, no PII, W3C trace ID everywhere, `X-Trace-Id` header |
| Claim creation | Out of scope; claims are seeded |

## Build plan (commit after each step)

| # | Step | Budget |
|---|---|---|
| 1 | Check the environment: .NET 10 SDK, Node LTS, Angular CLI, Docker, git | 5 min |
| 2 | Backend skeleton: solution, API + test projects, `docker-compose.yml`, config, `/health`, ProblemDetails, trace ID + logging middleware | 20 min |
| 3 | Domain entities, EF Core configuration, first migration, seed data | 25 min |
| 4 | `ClaimStateMachine` + unit tests | 10 min |
| 5 | Identity + JWT login, `/auth/me`, roles, claim access checks | 25 min |
| 6 | Claims: list (filter/sort/page), summary, detail, PUT, transitions, assign | 30 min |
| 7 | Activities/notes, documents, messages, reference data (dev inbound endpoint **cut**, see journal) | 20 min |
| 8 | Angular scaffold, Material, core (auth service, interceptors, guard), login page (session in an HttpOnly cookie, see journal) | 15 min |
| 9 | Caseload page: summary chips, filters, table | 15 min |
| 10 | Claim detail: header + actions, policy snapshot, details form, tabs (timeline, documents, messages) | 25 min |
| 11 | README run instructions, journal update, final check against Definition of Done | 10 min |

**Cut order if behind:** supervisor reassign UI → document categories → dev inbound endpoint → integration tests.

## Open items

- ~~Commit author~~: resolved; all commits now carry the developer as author.
- Known gaps after the build: no unsaved-changes guard on the claim page; the Back link doesn't restore caseload filters; no server-side token revocation (logout clears the cookie only); net payable is a display calculation in the browser.

## Kickoff prompt for Claude Code

> Read `CLAUDE.md`, `docs/HANDOFF.md`, `docs/api-contract.md` and `AI_JOURNAL.md`. Follow CLAUDE.md strictly. Start at step 1 of the build plan in HANDOFF.md. Push back where you disagree, ask before scope changes, commit after each step, and add journal entries for decisions.
