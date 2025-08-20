Backend (.NET 8 Minimal API)

Run

- dotnet restore
- dotnet run --project backend.csproj

Endpoints

- GET /api/health -> { status: "ok" }
- GET /api/auth/setup-needed -> { setup: boolean }
- GET /api/auth/admin-exists -> { admin: boolean }
- POST /api/auth/admin-setup -> { ok: true }
  - Body: { "id": "<adminId>", "password": "<adminPassword>" }
- POST /api/auth/login -> { token, user }
  - Body: { "id": "<id>", "password": "<password>" }
- POST /api/auth/signup -> { ok: true }
  - Body: { "id": "<id>", "password": "<password>" } (관리자 존재 시에만 허용)
- POST /api/math/add -> { sum }
- GET /api/site/settings -> { adminColor }
- PUT /api/site/settings -> { adminColor } (Header: x-role=admin)
  - Body: { "adminColor": "#xxxxxx" }

Notes

- Listens on http://0.0.0.0:5080
- CORS open for development; restrict for production.
- Replace demo token with JWT in production.
- DB: MariaDB via MySqlConnector. Default connection in appsettings.json.
