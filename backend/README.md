Backend (.NET 8 Minimal API)

Run

- dotnet restore
- dotnet run --project backend.csproj

Endpoints

- GET /api/health -> { status: "ok" }
- POST /api/auth/login -> { token, user }
  - Request: { "id": "admin", "password": "codexcli" }

Notes

- Listens on http://0.0.0.0:5080
- CORS open for development; restrict for production.
- Replace demo token with JWT in production.
