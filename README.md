# HRMS — Clean Architecture + Separate ASP.NET Core 8 MVC Frontend

A complete 5-project .NET 8 solution combining a **Clean Architecture Web API** backend (`HRMS.Api`) with a **separate ASP.NET Core 8 MVC frontend** (`HRMS.Web`) that communicates strictly over HTTP using a typed `HttpClient` and JWT Bearer authentication.

## Solution Structure

```text
HRMS.sln
├── start-dev.bat                 # Windows: launch API + MVC together
├── start-dev.sh                  # macOS/Linux: launch API + MVC together
└── src/
    ├── HRMS.Domain/              # Core entities, enums, role constants, exceptions & invariants
    ├── HRMS.Application/         # Use-case services, DTOs, port interfaces
    ├── HRMS.Infrastructure/      # EF Core DbContext, Fluent API configs, DbInitializer seed data, JWT/PBKDF2
    ├── HRMS.Api/                 # Web API backend (http://localhost:5080, Swagger at /swagger)
    └── HRMS.Web/                 # Separate ASP.NET Core 8 MVC frontend (http://localhost:5170)
```

## How Frontend & Backend Integrate

1. User logs in via `HRMS.Web` (`Account/Login`).
2. `HrmsApiClient` calls `POST http://localhost:5080/api/auth/login` on `HRMS.Api`.
3. `HRMS.Web` stores the returned **JWT token** securely in server-side ASP.NET Core Session (`HttpOnly` cookie — never exposed in browser JS) and signs in the user with Cookie Authentication for MVC route protection.
4. Every subsequent MVC page/action calls `HRMS.Api` with `Authorization: Bearer <token>`, where role rules and business invariants are enforced again server-side.

## How to Run (Prerequisites: .NET 8 SDK)

### Option 1 — Two Terminals (Works Everywhere)
```bash
# Terminal 1: Start Web API backend
dotnet run --project src/HRMS.Api

# Terminal 2: Start MVC frontend
dotnet run --project src/HRMS.Web
```

### Option 2 — One-Click Script
- **Windows:** Double-click `start-dev.bat`
- **macOS / Linux:** `chmod +x start-dev.sh && ./start-dev.sh`

### Option 3 — Visual Studio 2022
Open `HRMS.sln` → right-click Solution → **Configure Startup Projects** → select **Multiple startup projects** → set both `HRMS.Api` and `HRMS.Web` to **Start** → press **F5**.

- **MVC Frontend:** `http://localhost:5170`
- **Web API Swagger:** `http://localhost:5080/swagger`

## Seeded Test Accounts

| Role | Email | Password | Linked Employee |
| --- | --- | --- | --- |
| **HR** | `hr@hrms.local` | `Admin@123` | Ananya Sen (`EMP-1001`, 18 d) |
| **Manager** | `manager@hrms.local` | `Manager@123` | Rohan Mehta (`EMP-1002`, 16 d) |
| **Employee** | `employee@hrms.local` | `Employee@123` | Arjun Das (`EMP-1003`, 12 d) |
| **Employee** | `priya@hrms.local` | `Employee@123` | Priya Nair (`EMP-1004`, 15 d) |

## Seeded Test Scenarios

1. **Approve & deduct balance:** Sign in as HR/Manager → Leave Management → approve Arjun's Pending 3-day request (balance `12 → 9`).
2. **Reject preserves balance:** Reject Priya's Pending 2-day request (balance stays `15`).
3. **Negative-balance guard (`400 Bad Request`):** Try approving Kabir's Pending 4-day request while his balance is `2` days.
4. **No double deduction (`409 Conflict`):** Call approve on Arjun's already-Approved request via Swagger.
5. **Duplicate attendance guard (`409 Conflict`):** Try creating attendance for **today** for Ananya, Rohan, Arjun, Priya, or Kabir; then use **Edit** to update.
6. **Role protection (`403 Forbidden`):** Sign in as `employee@hrms.local` and attempt HR-only endpoints in Swagger or `/Employees/Create` in MVC.
