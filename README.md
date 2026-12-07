# ProtectYou Claims Workbench

A unified workbench for claims adjusters to manage their caseload, review claim details, move claims through their lifecycle, attach documents and communicate with partner repairers.

- **Backend:** ASP.NET Core (.NET 10), EF Core, PostgreSQL
- **Frontend:** Angular (standalone components, TypeScript)

> Run instructions will be added once the backend and frontend are scaffolded.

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
