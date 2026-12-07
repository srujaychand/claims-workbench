# Future Enhancements

Items deliberately left out of the time-boxed build. Each one has a reason it was deferred and a sketch of how it would fit the current design, so nothing here requires a rewrite.

---

## 1. Notifications (in-app + email)

**Why deferred:** Not requested in the brief. The caseload already shows what needs attention through computed flags (unread repairer messages, SLA overdue).

**Triggers**
- Claim assigned or reassigned to an adjuster
- Repairer replied to a message
- Claim approaching or past its SLA due date
- Status changed by someone other than the assignee (e.g. a supervisor)

**Design**
- **Transactional outbox:** the business change and an `OutboxMessage` row are written in the same DB transaction, so no event is lost if the process crashes.
- **Background worker** (`BackgroundService`) reads the outbox and creates `Notification` rows, then sends them through channels:
  - In-app: polling `GET /api/v1/notifications/unread-count` first, SignalR push later
  - Email: through an `IEmailSender` (SMTP / SendGrid), with a digest option so adjusters aren't flooded
- **User preferences:** per-trigger channel choice (in-app only, email, both, off).
- **Retries** with backoff, and a `Failed` state that can be inspected.

**API sketch**
```
GET   /api/v1/notifications?unreadOnly=true
PATCH /api/v1/notifications/{id}/read
GET   /api/v1/notifications/preferences
PUT   /api/v1/notifications/preferences
```

---

## 2. Reporting (async generation, notify when ready)

**Why deferred:** Not in the brief. Reports over large claim volumes are slow and shouldn't block a request.

**Example reports**
- Adjuster caseload and SLA performance (per market, per adjuster)
- Claims aging (open > 30 / 60 / 90 days)
- Status funnel and average time in each status
- Repairer response times

**Design: the async request–reply pattern**
1. `POST /api/v1/reports { type, filters, format }` → **`202 Accepted`** with `Location: /api/v1/reports/{jobId}`
2. A worker generates the file (CSV / XLSX / PDF) and stores it.
3. `GET /api/v1/reports/{jobId}` → `{ status: Queued | Running | Completed | Failed, downloadUrl? }`
4. When the report is finished, the user gets an **email and/or in-app notification** with a link (this reuses the notifications pipeline in §1).
5. Scheduled reports (e.g. weekly SLA summary to supervisors) use the same worker, triggered by a schedule.

Reports read from a **read replica or reporting views** so they don't load the transactional database.

---

## 3. Async delivery of repairer messages

**Current state:** Messages are saved and marked `Sent` synchronously (decision: keep the build simple). The gateway is called before the save, so a failed save after delivery can lead to a duplicate on resend. Inbound replies exist only in the seed data: the planned Development-only "simulate a repairer reply" endpoint was cut in step 7.

**Future:** Save as `Pending` → the outbox worker delivers it through `IRepairerGateway` to the partner's API or email → `Sent` / `Failed`, with retries. Inbound replies arrive through a webhook (`POST /api/v1/integrations/repairers/messages`) authenticated per partner.

---

## 4. SLA monitoring job

A scheduled job that flags claims approaching their SLA and raises notifications (§1). Today SLA status is computed at query time.

SLA rules per **market** and **loss type** (e.g. motor claims in market X must be acknowledged within 24h) would move from config into a table.

---

## 5. Claim lifecycle extensions

- **Reopening a claim:** `Closed → UnderReview`, supervisor-only, reason required.
- **Payments and reserves:** reserve history, payment approval limits per adjuster, payment status.
- **Fraud indicators:** rule-based flags (late notification, recent policy inception, repeat claimant).

---

## 6. Security hardening

- Refresh tokens with rotation (the session is already an HttpOnly `SameSite=Strict` cookie, which blocks cross-site requests; add an anti-forgery token if the cookie ever needs `SameSite=Lax`)
- Server-side session revocation: today logout only clears the cookie, so a copied token stays valid until it expires (60 min). A token denylist or a security-stamp check would close this.
- External identity provider (Entra ID / Keycloak) with SSO
- Field-level audit (who changed which field, old value → new value)
- Per-market data access rules (an adjuster sees only their markets' claims)
- Virus scanning of uploaded documents before they become downloadable

---

## 7. Observability

**Current state:** structured JSON logs to the console, one W3C trace ID per request (in logs, the `X-Trace-Id` header and error responses), PII kept out of logs by rule.

**Future:**
- **OpenTelemetry** export of logs, traces and metrics to a backend (Azure Monitor / Grafana / Elastic), so a trace ID can be searched across services.
- **`Microsoft.Extensions.Compliance.Redaction`:** tag DTO and entity fields with data classifications (e.g. `[PersonalData]`) so they're redacted automatically wherever they're logged. That turns the "don't log PII" rule into an enforced one.
- Frontend error reporting that sends the trace ID with client-side errors.
- Dashboards and alerts: error rate, p95 latency, 409 conflict rate, failed logins.

---

## 8. Platform and scale

- **Document storage:** move from local disk to blob storage (Azure Blob / S3) behind the existing `IFileStorage` interface.
- **Message broker:** replace the in-process outbox worker with RabbitMQ / Azure Service Bus when more than one service consumes events.
- **Service extraction:** the modular-monolith boundaries (Claims, Documents, Messaging, Identity) are where Messaging or Notifications could be split out first.
- **Search:** full-text search over claims, notes and messages.
- **Localisation:** UI translations, plus per-market date, number and currency formatting.

---

## 9. Outstanding liability exposure and approval authority

**Why deferred:** The definition is a business decision (adjuster estimate vs finance reserve, how excess is treated) that would be agreed with claims finance first. In a real insurer the reserve usually comes from the reserving or finance system.

**Design**
- **Per claim exposure:** open and undecided (New, Assigned, UnderReview, AwaitingInfo) = estimated amount − excess; Approved and not yet Settled = approved amount − excess; Declined, Settled and Closed = 0. Never below zero.
- **Totals per currency.** Six markets use different currencies, so totals are never summed across currencies without a dated FX rate source.
- **Approval authority:** an approval limit per adjuster (and per market). Approving above the limit moves the claim to a supervisor sign-off step instead of straight to Approved.

**API sketch**
```
GET /api/v1/claims/summary
  ... existing counts ...
  "exposure": [ { "currency": "GBP", "undecided": 182400.00, "approvedUnsettled": 41250.00 }, ... ]
```
