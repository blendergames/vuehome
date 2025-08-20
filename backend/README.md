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

- Crawler (admin-only for writes)
  - GET /api/crawler/jobs -> list jobs
  - POST /api/crawler/jobs -> create job { url, cron, enabled }
  - PUT /api/crawler/jobs/{id} -> update partial { url?, cron?, enabled? }
  - DELETE /api/crawler/jobs/{id}
  - POST /api/crawler/jobs/{id}/run -> queue immediate run
  - GET /api/crawler/results[?jobId=&page=&pageSize=] -> { items, total, page, pageSize }
    - pageSize allowlist: 100(default), 500, 1000, 5000, 10000
  - GET /api/crawler/results/{id} -> single result with content

Notes
- Scheduler: Internal BackgroundService checks every 30s, cron by Cronos.
- Timezone: UTC for last_run/next_run/fetched_at.
- Content: raw HTML stored in crawler_results.content (LONGTEXT).

Notes

- Listens on http://0.0.0.0:5080
- CORS open for development; restrict for production.
- Replace demo token with JWT in production.
- DB: MariaDB via MySqlConnector. Default connection in appsettings.json.
