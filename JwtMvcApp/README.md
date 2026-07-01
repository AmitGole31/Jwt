# JWT Auth Demo — ASP.NET Core MVC

A minimal but complete authentication flow built on **ASP.NET Core MVC (.NET 8)**:

- **Sign up** — create an account (passwords stored as salted PBKDF2 hashes)
- **Sign in** — credentials are checked, then a signed **JWT** is issued
- **Sign out** — clears the auth cookie
- **Protected pages** — guarded by `[Authorize]`; guests are redirected to sign in

## How the JWT flow works here

JWTs are usually associated with APIs (token in the `Authorization: Bearer` header).
This is a server-rendered MVC app where the browser navigates between pages, so the
token is stored in a **secure, HttpOnly cookie** and read back on every request:

1. On register/login, `TokenService` builds an HMAC-SHA256 JWT with the user's claims.
2. The token is written to an `HttpOnly` + `Secure` cookie named `jwt`.
3. `AddJwtBearer` is configured (in `Program.cs`) to read the token from that cookie
   via the `OnMessageReceived` event instead of the `Authorization` header.
4. `[Authorize]` then works on any controller/action. A `401` is turned into a
   redirect to `/Account/Login` via the `OnChallenge` event.
5. Sign-out simply deletes the cookie.

This keeps the JWT out of JavaScript's reach (mitigating XSS token theft) while still
working with normal page navigation.

## Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- A database (default config uses **SQL Server LocalDB**, which ships with Visual
  Studio / the SQL Server tooling on Windows). See "Using a different database" below
  if you're not on Windows.

## Run it

```bash
dotnet restore
dotnet run
```

Then open the **https://** URL shown in the console (e.g. `https://localhost:7150`).

> Use the HTTPS address. The auth cookie is marked `Secure`, so it is only sent over
> HTTPS. `app.UseHttpsRedirection()` will bounce HTTP requests to HTTPS automatically.

The database and `Users` table are created automatically on first run
(`db.Database.EnsureCreated()` in `Program.cs`).

If you hit a dev-certificate warning the first time, trust the local cert once:

```bash
dotnet dev-certs https --trust
```

## Try the flow

1. Click **Sign up**, create an account → you land on the **Dashboard**.
2. The Dashboard shows the exact claims decoded from your token.
3. Click **Sign out** → you're sent back to **Sign in**.
4. While signed out, visit `/Home/Dashboard` directly → you're redirected to sign in
   with a `returnUrl`, and bounced back after logging in.

## Configuration

`appsettings.json`:

- **`Jwt:Key`** — the signing secret. **Change this** to a long random value (32+
  chars). In real apps load it from user-secrets / environment variables, not source.
- `Jwt:Issuer`, `Jwt:Audience`, `Jwt:ExpiryMinutes` — token metadata and lifetime.
- `ConnectionStrings:DefaultConnection` — the database connection string.

Set the secret out of source control during development:

```bash
dotnet user-secrets init
dotnet user-secrets set "Jwt:Key" "your-long-random-secret-key-32-chars-min"
```

## Using a different database

Edit `ConnectionStrings:DefaultConnection` in `appsettings.json`.

- **SQL Server (full / Express):**
  `Server=localhost;Database=JwtMvcAppDb;User Id=sa;Password=Your_password123;TrustServerCertificate=True`
- **SQLite (cross-platform, zero setup):**
  1. Add the package: `dotnet add package Microsoft.EntityFrameworkCore.Sqlite`
  2. In `Program.cs` replace `options.UseSqlServer(...)` with
     `options.UseSqlite("Data Source=app.db")`.

## Moving from EnsureCreated to migrations

`EnsureCreated()` is fine for a demo but doesn't support schema upgrades. For real
projects, remove the `EnsureCreated()` block and use EF Core migrations:

```bash
dotnet tool install --global dotnet-ef
dotnet ef migrations add InitialCreate
dotnet ef database update
```

(Then call `db.Database.Migrate()` on startup instead, if you want auto-apply.)

## Project layout

```
JwtMvcApp/
├── Program.cs                  # DI, JWT auth (reads token from cookie), pipeline
├── appsettings.json            # connection string + JWT settings
├── Controllers/
│   ├── AccountController.cs     # Register / Login / Logout
│   └── HomeController.cs        # Index (public) + Dashboard ([Authorize])
├── Models/
│   ├── User.cs                  # EF entity
│   ├── RegisterViewModel.cs
│   └── LoginViewModel.cs
├── Data/
│   └── AppDbContext.cs          # EF Core context (Users, unique email)
├── Helpers/
│   └── PasswordHasher.cs        # PBKDF2 hashing/verification (no extra deps)
├── Services/
│   ├── ITokenService.cs
│   └── TokenService.cs          # builds the signed JWT
├── Views/
│   ├── Account/ Login, Register, AccessDenied
│   ├── Home/    Index, Dashboard
│   └── Shared/  _Layout, _ValidationScriptsPartial
└── wwwroot/css/site.css
```

## Notes for production

- Store `Jwt:Key` and connection strings in a secret manager, not `appsettings.json`.
- "Keep me signed in" persists the cookie for 7 days, but the JWT itself still expires
  per `Jwt:ExpiryMinutes`. For seamless long sessions, add **refresh tokens**.
- Add rate limiting / lockout on the login endpoint.
- Consider roles/policies if you need authorization beyond "is signed in".
