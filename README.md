# GameLeaderboard

REST API for game scores and leaderboards. Portfolio project built during my transition from Unity to .NET backend.

## Overview

A small but real ASP.NET Core API where users can register, log in, submit scores, and view leaderboards. Authentication is JWT-based and the data layer uses EF Core against SQL Server. The solution is split into the standard layers (API, Infrastructure, Domain) plus unit and integration test projects.

![Swagger UI](docs/SwaggerImage.png)

## Tools used

- **.NET 10 / ASP.NET Core** — REST API.
- **EF Core 10** — data access, SQL Server provider in production, SQLite in-memory provider in integration tests.
- **JWT Bearer authentication** — `Microsoft.AspNetCore.Authentication.JwtBearer`.
- **FluentValidation** — request validation.
- **Serilog** — structured logging, configured via `appsettings.json`.
- **NSwag** — OpenAPI document + Swagger UI in Development.
- **xUnit + FluentAssertions** — both test projects.
- **Moq** — used by unit tests for mocking dependencies.
- **Microsoft.AspNetCore.Mvc.Testing** — used by integration tests for in-memory hosting (`WebApplicationFactory<Program>`).

## Authentication

The API uses a short-lived access token plus a long-lived refresh token.

- **Access token** — JWT, 15 minutes, sent as `Authorization: Bearer ...` on every authenticated request.
- **Refresh token** — random string, 7 days, swapped for a new pair via `/api/Auth/refresh`. Stored as a SHA256 hash, not in plaintext.

The token-issuing endpoints (`register`, `login`, `refresh`) return:

```json
{
  "accessToken": "eyJhbGc...",
  "refreshToken": "RWxQa2x...",
  "expiresIn": 900
}
```

`expiresIn` is the access-token lifetime in seconds.

If a revoked refresh token is reused, the whole token family for that login is revoked — the user has to log in again. See `GameLeaderboard.Api/GameLeaderboard.Api.http` for an example of the full flow.

## Roles and authorization

Two roles: `User` (default on registration) and `Admin` (assigned manually). The role is stored as a string column on `User`, included as a claim on the JWT access token, and read by `[Authorize(Roles = "Admin")]`. Role changes only take effect on the next token (re-login or refresh).

### Becoming an admin

In Development, the API seeds an admin on startup if `Admin:Email` and `Admin:Password` are set in User Secrets (see the [Development](#development) section for the full User Secrets example). If the user already exists, the seed just promotes them. In Production the seed is off — admin onboarding goes through a controlled process instead.

To promote an existing user manually:

```sql
UPDATE Users SET Role = 'Admin' WHERE Email = 'someone@example.com';
```

Admin-only endpoints (`/api/Admin/users`, `/api/Admin/users/{id}/role`, and `DELETE /api/Leaderboard/{id}`) require an Admin token — no token returns 401, non-admin returns 403. Admins cannot change their own role: the service returns 400 to avoid locking out the last admin. See `GameLeaderboard.Api/GameLeaderboard.Api.http` for example calls.

## Project layout

```
GameLeaderboard.Domain/             Entities and domain types
GameLeaderboard.Infrastructure/     EF Core, services, validators, JWT setup
GameLeaderboard.Api/                Controllers, Program.cs, OpenAPI config
GameLeaderboard.UnitTests/          Class-level tests with mocked dependencies
GameLeaderboard.IntegrationTests/   End-to-end tests through the real pipeline
```

## Prerequisites

- **.NET 10 SDK**
- **SQL Server LocalDB** (for Development) — ships with Visual Studio, or install via the SQL Server Express LocalDB component.
- **`dotnet-ef`** tool, only if you want to run migrations from the command line: `dotnet tool install --global dotnet-ef`

## Running the tests

Both test projects use xUnit and can be run from the solution root.

### Unit tests

```bash
dotnet test GameLeaderboard.UnitTests
```

These don't need any database or configuration — they test classes in isolation, using Moq for dependencies and EF Core's InMemory provider where a `DbContext` is needed.

### Integration tests

```bash
dotnet test GameLeaderboard.IntegrationTests
```

These boot the real ASP.NET Core pipeline in memory and make HTTP calls against it. The database is replaced with SQLite `:memory:` so no external setup is required.

## Running the API

The environment (`Development` or `Production`) is selected via `ASPNETCORE_ENVIRONMENT`, which is set in `GameLeaderboard.Api/Properties/launchSettings.json`. Change the value of the profile you want to use, or duplicate the profile and create a `Production` one.

The matching `appsettings.{Environment}.json` file is loaded on top of the base `appsettings.json`. Each environment file can override anything from the base — typically JWT settings, the connection string, and the Serilog log levels for that environment.

### Development

1. Create `GameLeaderboard.Api/appsettings.Development.json` if it isn't there yet, with at least:

   ```json
   {
     "Serilog": {
       "MinimumLevel": {
         "Default": "Debug",
         "Override": {
           "Microsoft": "Information",
           "Microsoft.EntityFrameworkCore.Database.Command": "Information",
           "Microsoft.Hosting.Lifetime": "Information",
           "System": "Warning"
         }
       }
     },
     "Jwt": {
       "Issuer": "GameLeaderboard",
       "Audience": "GameLeaderboard",
       "AccessTokenMinutes": 15
     },
     "RefreshToken": {
       "ExpiryDays": 7
     },
     "Database": {
       "AutoMigrate": true
     }
   }
   ```

   `Database:AutoMigrate` defaults to `false` in the base `appsettings.json`; the Development file overrides it to `true` so the schema is migrated automatically on startup for convenience.

2. Put the JWT secret, connection string, and admin seed credentials in User Secrets — don't commit them to `appsettings.*.json`. Example values:

   ```json
   {
     "Jwt:Secret": "<at least 32 characters of random text>",
     "ConnectionStrings:GameLeaderboard": "Server=(localdb)\\mssqllocaldb;Database=GameLeaderboard;Trusted_Connection=True;TrustServerCertificate=True;",
     "Admin:Email": "admin@gameleaderboard.local",
     "Admin:Password": "Admin1234"
   }
   ```

   `Admin:Email` and `Admin:Password` are optional — if set, the API seeds an admin account on startup (see [Roles and authorization](#roles-and-authorization)).

3. Apply migrations. In Development `Database:AutoMigrate` is `true`, so the API migrates on startup — but you can also run it manually:

   ```bash
   dotnet ef database update --project GameLeaderboard.Infrastructure --startup-project GameLeaderboard.Api
   ```

4. Make sure the active `launchSettings.json` profile has `"ASPNETCORE_ENVIRONMENT": "Development"`, then run:

   ```bash
   dotnet run --project GameLeaderboard.Api
   ```

   Swagger UI is available at http://localhost:5149/swagger in Development (port defined in `launchSettings.json`).

### Production

1. Provide an `appsettings.Production.json` with the non-secret config:

   ```json
   {
     "Serilog": {
       "MinimumLevel": {
         "Default": "Information",
         "Override": {
           "Microsoft": "Warning",
           "System": "Warning"
         }
       }
     },
     "Jwt": {
       "Issuer": "GameLeaderboard",
       "Audience": "GameLeaderboard",
       "AccessTokenMinutes": 15
     },
     "RefreshToken": {
       "ExpiryDays": 7
     }
   }
   ```

2. Provide the JWT secret and connection string through environment variables — never check them into the repo:

   ```bash
   Jwt__Secret=<long, random, kept secret>
   ConnectionStrings__GameLeaderboard=<your production SQL Server connection string>
   ```

3. Set `"ASPNETCORE_ENVIRONMENT": "Production"` in the `launchSettings.json` profile you're running (or set the env var another way), then run:

   ```bash
   dotnet run --project GameLeaderboard.Api
   ```

   Startup migration is driven by the `Database:AutoMigrate` configuration flag, which defaults to `false` and is left unset in Production — so the app does **not** touch the schema on boot. Apply migrations as a deliberate deploy step instead:

   ```bash
   dotnet ef database update --project GameLeaderboard.Infrastructure --startup-project GameLeaderboard.Api
   ```
