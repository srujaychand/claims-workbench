# Claims Workbench — API Contract v1

**Status:** Agreed before implementation. Any change to an endpoint, field or status code must update this file in the same commit (see `CLAUDE.md` §0).

The generated OpenAPI document (`/openapi/v1.json`) must match this contract. If they differ, this file is the intent and the code is the bug.

---

## 1. Conventions

| Topic | Rule |
|---|---|
| Base path | `/api/v1` |
| Format | JSON, camelCase. Enums as strings |
| Dates | ISO 8601 in UTC, e.g. `2026-12-06T17:32:10Z`. Date-only fields (`lossDate`, policy dates) as `YYYY-MM-DD` |
| Money | `{ "amount": 1234.50, "currency": "GBP" }`. Amount has 2 decimal places; currency is ISO 4217 |
| Auth | Session cookie `pv_access` (HttpOnly, set by `POST /auth/login`) on every endpoint except `POST /auth/login`, `POST /auth/logout` and `GET /health`. `Authorization: Bearer <jwt>` is also accepted (tests, tools); the header wins if both are present |
| Paging | Query `page` (from 1, default 1) and `pageSize` (default 20, max 100). Response: `{ items, page, pageSize, totalCount }` |
| Concurrency | `GET /claims/{id}` returns `ETag: "<version>"`. Requests that change the claim row require `If-Match: "<version>"`: missing → `428`, malformed → `400`, stale → `409` with a `currentVersion` extension. Successful writes return the new `ETag` |
| Errors | ProblemDetails (RFC 9457), always with `traceId` |
| Tracing | Every response carries `X-Trace-Id: <W3C trace id>`, the same value as `traceId` in errors and in server logs. An incoming `traceparent` header is honoured |

### Status codes

| Code | Meaning |
|---|---|
| `200` / `201` / `204` | Success |
| `400` | Validation failed (`ValidationProblemDetails` with an `errors` map) |
| `401` | Not authenticated, or token expired |
| `403` | Authenticated but not allowed: wrong role, **or the claim is assigned to another adjuster** (message says so) |
| `404` | Resource does not exist |
| `409` | Version conflict: `If-Match` doesn't match the current version |
| `422` | Request is valid but breaks a business rule (e.g. invalid status transition, editing a closed claim) |
| `428` | `If-Match` header missing where required |

### Error examples

**400 — validation**
```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": { "vehicleRegistration": ["Vehicle registration is required for motor claims."] },
  "traceId": "4bf92f3577b34da6a3ce929d0e0e4736"
}
```

**403 — another adjuster's claim**
```json
{
  "title": "Claim not assigned to you",
  "status": 403,
  "detail": "Claim CLM-UK-2026-000317 is assigned to another adjuster.",
  "traceId": "4bf92f35…"
}
```

**409 — version conflict**
```json
{
  "title": "Claim was modified by another user",
  "status": 409,
  "detail": "Reload the claim and try again.",
  "currentVersion": 8,
  "traceId": "4bf92f35…"
}
```

**422 — invalid transition**
```json
{
  "title": "Invalid status transition",
  "status": 422,
  "detail": "Cannot move claim from 'UnderReview' to 'Settled'.",
  "allowedTransitions": ["AwaitingInfo", "Approved", "Declined"],
  "traceId": "4bf92f35…"
}
```

---

## 2. Roles and authorisation

| Action | Adjuster | Supervisor |
|---|---|---|
| List / view claims | Only claims assigned to them | All claims |
| Edit claim, change status, add note, upload document, message repairer | Only claims assigned to them | Any claim |
| Assign / reassign claim | ✗ (403) | ✓ |
| List adjusters | ✗ (403) | ✓ |

The current user always comes from the JWT. IDs in the request never establish identity.

---

## 3. Enums

| Enum | Values |
|---|---|
| `ClaimStatus` | `New`, `Assigned`, `UnderReview`, `AwaitingInfo`, `Approved`, `Declined`, `Settled`, `Closed` |
| `LossType` | `Motor`, `Property` |
| `ClaimantType` | `Policyholder`, `ThirdParty` |
| `Priority` | `Low`, `Medium`, `High`, `Urgent` |
| `Market` | `UK`, `IE`, `IN`, `AE`, `SG`, `AU` |
| `DocumentCategory` | `Photo`, `Estimate`, `Invoice`, `PoliceReport`, `Correspondence`, `Other` |
| `MessageDirection` | `Outbound` (adjuster → repairer), `Inbound` (repairer → adjuster) |
| `ActivityType` | `Created`, `Assigned`, `StatusChanged`, `ClaimUpdated`, `NoteAdded`, `DocumentUploaded`, `MessageSent`, `MessageReceived` |
| `Role` | `Adjuster`, `Supervisor` |

### Markets (assumed — the brief doesn't name them)

| Market | Currency | SLA (days from report to settlement) |
|---|---|---|
| `UK` | GBP | 30 |
| `IE` | EUR | 30 |
| `IN` | INR | 45 |
| `AE` | AED | 30 |
| `SG` | SGD | 21 |
| `AU` | AUD | 30 |

A claim's currency is its market's currency and never changes.

### Status state machine

| From | Allowed to | Notes |
|---|---|---|
| `New` | `Assigned` | **Only** via `POST /claims/{id}/assign` |
| `Assigned` | `UnderReview` | |
| `UnderReview` | `AwaitingInfo`, `Approved`, `Declined` | `AwaitingInfo` and `Declined` need `reason`; `Approved` needs `approvedAmount` |
| `AwaitingInfo` | `UnderReview` | |
| `Approved` | `Settled` | |
| `Declined` | `Closed` | |
| `Settled` | `Closed` | |
| `Closed` | — | Reopening is out of scope |

---

## 4. Shared shapes

```ts
type Money = { amount: number; currency: string };
type UserRef = { id: string; name: string };
type RepairerRef = { id: string; name: string };
```

### ClaimListItem
```ts
{
  id: string;                   // GUID
  claimNumber: string;          // e.g. "CLM-UK-2026-000317"
  claimantName: string;
  lossType: LossType;
  market: Market;
  status: ClaimStatus;
  priority: Priority;
  assignedAdjuster: UserRef | null;   // null only when status = New
  reportedAt: string;           // UTC
  slaDueDate: string;           // UTC
  isSlaOverdue: boolean;        // computed: not Closed and slaDueDate < now
  daysOpen: number;             // whole days from reportedAt to now (or to closedAt)
  estimatedAmount: Money;
  approvedAmount: Money | null; // null until Approved
  unreadMessageCount: number;   // inbound repairer messages with readAt = null
  lastActivityAt: string;       // computed from activities, NOT stored on the claim
}
```

### ClaimDetail (superset of ClaimListItem)
```ts
ClaimListItem & {
  lossDate: string;             // YYYY-MM-DD
  lossLocation: string;
  lossDescription: string;
  claimantType: ClaimantType;
  claimantEmail: string | null;
  claimantPhone: string | null;
  vehicleRegistration: string | null;  // required when lossType = Motor
  propertyAddress: string | null;      // required when lossType = Property
  closedAt: string | null;
  policy: {
    id: string;
    policyNumber: string;
    holderName: string;
    product: string;            // e.g. "Comprehensive Motor", "Home Buildings & Contents"
    inceptionDate: string;      // YYYY-MM-DD
    expiryDate: string;         // YYYY-MM-DD
    excess: Money;
    coverageLimit: Money;
    isLossDateCovered: boolean; // computed: inceptionDate <= lossDate <= expiryDate
  };
  allowedTransitions: ClaimStatus[];  // already filtered for the current user
  version: number;              // same value as the ETag
}
```

The detail page shows **approved amount − excess = net payable** as a display calculation only. No payment logic.

---

## 5. Endpoints

### 5.1 Auth

#### `POST /api/v1/auth/login` — anonymous
```json
// Request
{ "email": "priya.sharma@protectyou.example", "password": "…" }

// 200 OK
{
  "expiresAt": "2026-12-06T18:32:10Z",
  "user": { "id": "…", "name": "Priya Sharma", "email": "priya.sharma@protectyou.example", "role": "Adjuster" }
}
```
The token is **not** in the body. It is set as a cookie that scripts cannot read:

`Set-Cookie: pv_access=<jwt>; expires=<expiresAt>; path=/api; samesite=strict; httponly; secure`

- `Secure` is on everywhere except local Development (the dev API runs on plain HTTP).
- `SameSite=Strict` keeps the cookie off cross-site requests (CSRF protection). The Angular dev origin (`localhost:4200`) and the API (`localhost:5080`) are the same site, so the browser still sends it; the client must send requests with credentials (`withCredentials`).

`401` with a generic message (`"Invalid email or password."`) on bad credentials. It never says which part was wrong. After 5 failed attempts the account is locked for 5 minutes; a locked account gets the same `401`. Tokens last 60 minutes; there's no refresh.

#### `POST /api/v1/auth/logout` — anonymous
`204`. Clears the session cookie. Works even when the session has already expired. (The JWT itself stays valid until it expires; there is no server-side revocation.)

#### `GET /api/v1/auth/me`
`200` → the same `user` object. The frontend calls this on start-up to learn whether a session exists; `401` means signed out.

---

### 5.2 Claims

#### `GET /api/v1/claims` — paged `ClaimListItem`

| Query | Type | Notes |
|---|---|---|
| `status` | `ClaimStatus[]` | Repeatable: `?status=UnderReview&status=AwaitingInfo` |
| `market` | `Market[]` | Repeatable |
| `lossType` | `LossType` | |
| `priority` | `Priority[]` | Repeatable |
| `slaOverdue` | `boolean` | |
| `assignedTo` | `string` | Supervisor only: an adjuster ID, or `unassigned`. Ignored for adjusters |
| `search` | `string` | Case-insensitive contains on claim number, claimant name, policy number, vehicle registration |
| `sort` | `string` | `slaDueDate` (default), `priority`, `reportedAt`, `claimNumber`, `estimatedAmount`. Prefix `-` for descending |
| `page`, `pageSize` | `int` | See conventions |

`priority` sorts by severity (`Urgent` first when descending), not alphabetically. Closed claims are excluded unless `status` includes `Closed`.

#### `GET /api/v1/claims/summary`
Counts for the caseload chips, over the same claims the user can see (adjuster: own; supervisor: all, or `?assignedTo=`).
```json
{
  "open": 18,             // status != Closed
  "slaOverdue": 3,
  "dueIn48h": 2,          // open and slaDueDate within the next 48 hours
  "awaitingMe": 11,       // Assigned, UnderReview, Approved, or has unread inbound messages
  "awaitingOthers": 4,    // AwaitingInfo
  "unreadMessages": 5     // total unread inbound messages
}
```

#### `GET /api/v1/claims/{id}` — `ClaimDetail`
Response header `ETag: "7"`. `403` for another adjuster's claim, `404` if it doesn't exist.

#### `PUT /api/v1/claims/{id}` — edit details
Requires `If-Match`. Sends **all** editable fields (full replacement of the editable set).
```json
{
  "lossDate": "2026-11-28",
  "lossLocation": "M25 J10, Surrey",
  "lossDescription": "Rear-end collision in slow traffic.",
  "priority": "High",
  "estimatedAmount": 4200.00,
  "claimantName": "Daniel Hughes",
  "claimantType": "Policyholder",
  "claimantEmail": "d.hughes@example.com",
  "claimantPhone": "+44 7700 900123",
  "vehicleRegistration": "AB12 CDE",
  "propertyAddress": null
}
```
- `estimatedAmount` is a number with at most 2 decimal places; its currency is always the claim's currency.
- `lossDate` can't be in the future.
- `vehicleRegistration` is required for `Motor` and must be empty for `Property`; `propertyAddress` the reverse → else `400`.
- Empty optional strings are stored as `null`.
- A `PUT` that changes nothing returns `200` with the same version and writes no activity.
- **Not editable here:** `status`, `assignedAdjuster`, `approvedAmount`, `policy`, `market`, `lossType`, `claimNumber`.
- `200` → updated `ClaimDetail` + new `ETag`. `422` if the claim is `Settled` or `Closed`.
- Writes a `ClaimUpdated` activity listing the changed fields.

#### `POST /api/v1/claims/{id}/transitions` — change status
Requires `If-Match`.
```json
{ "toStatus": "Approved", "approvedAmount": 3850.00, "reason": "Repair quote verified." }
```
| Field | Rule |
|---|---|
| `toStatus` | Must be in the claim's `allowedTransitions` → else `422` |
| `reason` | Required for `AwaitingInfo` and `Declined` → else `400`. Optional otherwise (max 1000 chars) |
| `approvedAmount` | Required for `Approved`, and only allowed there. Must be > 0, at most 2 decimal places and ≤ the policy's `coverageLimit` → else `400` |

`200` → updated `ClaimDetail` + new `ETag`. Writes a `StatusChanged` activity. Moving to `Closed` sets `closedAt`.

#### `POST /api/v1/claims/{id}/assign` — Supervisor only
Requires `If-Match`.
```json
{ "adjusterId": "…" }
```
- Claim `New` → sets the adjuster and moves it to `Assigned`.
- Already assigned → reassigns; status doesn't change.
- Assigning to the adjuster who already has it → `200`, no change, no activity.
- `400` if the user isn't an adjuster or doesn't cover the claim's market. `422` if the claim is `Closed`.
- `200` → updated `ClaimDetail` + new `ETag`. Writes an `Assigned` activity.

---

### 5.3 Activities and notes

#### `GET /api/v1/claims/{id}/activities` — newest first, not paged
```json
[
  {
    "id": "…",
    "type": "StatusChanged",
    "createdBy": { "id": "…", "name": "Priya Sharma" },
    "createdAt": "2026-12-06T17:32:10Z",
    "summary": "Status changed from Under Review to Approved",
    "data": { "from": "UnderReview", "to": "Approved", "reason": "Repair quote verified.",
              "approvedAmount": { "amount": 3850.00, "currency": "GBP" } }
  }
]
```
`createdBy` is the user who performed the action, or `null` for system or inbound-repairer events. Naming convention across the API: `createdBy`/`createdAt`, `uploadedBy`/`uploadedAt`, `sentBy`/`sentAt`. `data` depends on `type`:

| Type | `data` |
|---|---|
| `Created` | `{}` |
| `Assigned` | `{ fromAdjuster: UserRef \| null, toAdjuster: UserRef }` |
| `StatusChanged` | `{ from, to, reason?, approvedAmount? }` |
| `ClaimUpdated` | `{ changedFields: string[] }` |
| `NoteAdded` | `{ text }` |
| `DocumentUploaded` | `{ documentId, fileName, category }` |
| `MessageSent` / `MessageReceived` | `{ messageId, repairer: RepairerRef }` |

#### `POST /api/v1/claims/{id}/notes`
```json
{ "text": "Called claimant; photos to follow by Friday." }   // 1–2000 chars
```
`201` → the created activity. No `If-Match` (append-only). Allowed in any status. Text is trimmed; blank → `400`.

---

### 5.4 Documents

#### `GET /api/v1/claims/{id}/documents` — newest first
```json
[
  {
    "id": "…",
    "fileName": "front-bumper.jpg",
    "contentType": "image/jpeg",
    "sizeBytes": 482113,
    "category": "Photo",
    "uploadedBy": { "id": "…", "name": "Priya Sharma" },
    "uploadedAt": "2026-12-06T16:05:44Z"
  }
]
```

#### `POST /api/v1/claims/{id}/documents` — `multipart/form-data`
| Part | Rule |
|---|---|
| `file` | Required, not empty. Max **10 MB**. `application/pdf` (`.pdf`), `image/jpeg` (`.jpg`/`.jpeg`) or `image/png` (`.png`); the extension must match the type, and the file's first bytes must match too (PDF/JPEG/PNG signature) |
| `category` | Required `DocumentCategory` |

`201` → the document metadata, with a `Location` header pointing at its content. `400` for a bad type, extension, signature or size (a request body over ~11 MB is refused before it is read, also `400`). `422` if the claim is `Closed`. The file is stored under a generated name; the original name (path removed) is metadata only.

#### `GET /api/v1/claims/{id}/documents/{documentId}/content`
Streams the file with its `Content-Type`, `Content-Disposition: attachment; filename="…"` and `X-Content-Type-Options: nosniff`. The same claim access check applies. `404` if the document doesn't exist on this claim.

---

### 5.5 Repairer messages

#### `GET /api/v1/claims/{id}/messages` — oldest first
```json
[
  {
    "id": "…",
    "repairer": { "id": "…", "name": "Northside Auto Body" },
    "direction": "Outbound",
    "body": "Please send an itemised quote for the rear bumper.",
    "sentBy": { "id": "…", "name": "Priya Sharma" },   // null for Inbound
    "sentAt": "2026-12-05T10:12:00Z",
    "status": "Sent",
    "readAt": null                                     // only meaningful for Inbound
  }
]
```

#### `POST /api/v1/claims/{id}/messages`
```json
{ "repairerId": "…", "body": "…" }   // body 1–4000 chars
```
- Delivered **synchronously** through `IRepairerGateway`; `status` is `Sent` in the response.
- Body is trimmed; blank → `400`. `400` if the repairer doesn't exist or isn't in the claim's market. `422` if the claim is `Closed`.
- `201` → the message. Writes a `MessageSent` activity.

#### `POST /api/v1/claims/{id}/messages/mark-read`
Marks all unread inbound messages on the claim as read. `204`. Doesn't change the claim's version.

Inbound (repairer → adjuster) messages come only from the seed data in v1; there is no endpoint to create them.

---

### 5.6 Reference data

#### `GET /api/v1/repairers?market=UK`
Any authenticated user. `market` is optional (all repairers when omitted; unknown value → `400`). Ordered by name.
```json
[ { "id": "…", "name": "Northside Auto Body", "market": "UK", "email": "…", "phone": "…" } ]
```

#### `GET /api/v1/adjusters` — Supervisor only
For the reassign dropdown. Ordered by name. `openClaimCount` = claims assigned to them that aren't `Closed`.
```json
[ { "id": "…", "name": "Priya Sharma", "email": "…", "markets": ["UK", "IE"], "openClaimCount": 12 } ]
```

#### `GET /health` — anonymous
`200` when the API and database are reachable.

---

## 6. Deliberately not in v1

Claim creation (claims arrive from a separate first-notice-of-loss system and are seeded here), reopening closed claims, deleting documents, simulating inbound repairer replies, notifications, reporting, refresh tokens. See `docs/FUTURE.md`.
