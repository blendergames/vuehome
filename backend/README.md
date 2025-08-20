Backend (.NET 8 Minimal API)

Run

- dotnet restore
- dotnet run --project backend.csproj

Endpoints

- GET /api/health -> { status: "ok" }
- GET /api/auth/setup-needed -> { setup: boolean }
- POST /api/auth/admin-setup -> { ok: true }
  - Body: { "id": "<adminId>", "password": "<adminPassword>" }
- POST /api/auth/login -> { token, user }
  - Body: { "id": "<id>", "password": "<password>" }
- POST /api/math/add -> { sum }

Notes

- Listens on http://0.0.0.0:5080
- CORS open for development; restrict for production.
- Replace demo token with JWT in production.
- DB: MariaDB via MySqlConnector. Default connection in appsettings.json.
