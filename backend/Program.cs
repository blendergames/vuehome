using System.Text.Json.Serialization;
using MySqlConnector;
using BCrypt.Net;
using Cronos;
using System.Net.Http.Headers;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.UseUrls("http://0.0.0.0:5080");

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHttpClient();

builder.Services.AddCors(options =>
{
    options.AddPolicy("ViteDev", policy =>
        policy.AllowAnyOrigin()
              .AllowAnyHeader()
              .AllowAnyMethod());
});

// DB 준비: users 테이블 생성 및 커넥션 팩토리
string? connStr = builder.Configuration.GetConnectionString("Default")
    ?? Environment.GetEnvironmentVariable("CONNECTION_STR");

if (string.IsNullOrWhiteSpace(connStr))
{
    throw new InvalidOperationException("Database connection string is not configured.");
}

static async Task EnsureUsersTableAsync(string connectionString)
{
    await using var conn = new MySqlConnection(connectionString);
    await conn.OpenAsync();
    var sql = @"CREATE TABLE IF NOT EXISTS users (
        id INT AUTO_INCREMENT PRIMARY KEY,
        username VARCHAR(64) NOT NULL UNIQUE,
        password_hash VARCHAR(255) NOT NULL,
        role VARCHAR(32) NOT NULL
    ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;";
    await using var cmd = new MySqlCommand(sql, conn);
    await cmd.ExecuteNonQueryAsync();
}

static async Task EnsureSettingsTableAsync(string connectionString)
{
    await using var conn = new MySqlConnection(connectionString);
    await conn.OpenAsync();
    var sql = @"CREATE TABLE IF NOT EXISTS settings (
        skey VARCHAR(64) PRIMARY KEY,
        svalue VARCHAR(255) NOT NULL
    ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;";
    await using var cmd = new MySqlCommand(sql, conn);
    await cmd.ExecuteNonQueryAsync();

    // 기본 adminColor가 없으면 추가
    await using var check = new MySqlCommand("SELECT COUNT(*) FROM settings WHERE skey='adminColor'", conn);
    var count = Convert.ToInt64(await check.ExecuteScalarAsync());
    if (count == 0)
    {
        await using var ins = new MySqlCommand("INSERT INTO settings (skey, svalue) VALUES ('adminColor', '#22c55e')", conn);
        await ins.ExecuteNonQueryAsync();
    }
}

await EnsureUsersTableAsync(connStr);
await EnsureSettingsTableAsync(connStr);

// 크롤러 테이블
static async Task EnsureCrawlerTablesAsync(string connectionString)
{
    await using var conn = new MySqlConnection(connectionString);
    await conn.OpenAsync();
    var jobs = @"CREATE TABLE IF NOT EXISTS crawler_jobs (
        id INT AUTO_INCREMENT PRIMARY KEY,
        url TEXT NOT NULL,
        cron VARCHAR(64) NOT NULL,
        enabled TINYINT(1) NOT NULL DEFAULT 1,
        last_run DATETIME NULL,
        next_run DATETIME NULL
    ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;";
    await using (var cmd = new MySqlCommand(jobs, conn))
        await cmd.ExecuteNonQueryAsync();

    var results = @"CREATE TABLE IF NOT EXISTS crawler_results (
        id INT AUTO_INCREMENT PRIMARY KEY,
        job_id INT NOT NULL,
        url TEXT NOT NULL,
        fetched_at DATETIME NOT NULL,
        content LONGTEXT NOT NULL,
        FOREIGN KEY (job_id) REFERENCES crawler_jobs(id) ON DELETE CASCADE
    ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;";
    await using (var cmd2 = new MySqlCommand(results, conn))
        await cmd2.ExecuteNonQueryAsync();
}

await EnsureCrawlerTablesAsync(connStr);
builder.Services.AddHostedService(sp => new CrawlerService(connStr, sp.GetRequiredService<IHttpClientFactory>()));

var app = builder.Build();

app.UseCors("ViteDev");

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapGet("/api/health", () => Results.Ok(new { status = "ok" }));

app.MapGet("/api/auth/setup-needed", async () =>
{
    await using var conn = new MySqlConnection(connStr);
    await conn.OpenAsync();
    await using var cmd = new MySqlCommand("SELECT COUNT(*) FROM users", conn);
    var count = Convert.ToInt64(await cmd.ExecuteScalarAsync());
    return Results.Ok(new { setup = count == 0 });
});

app.MapGet("/api/auth/admin-exists", async () =>
{
    await using var conn = new MySqlConnection(connStr);
    await conn.OpenAsync();
    await using var cmd = new MySqlCommand("SELECT COUNT(*) FROM users WHERE role='admin'", conn);
    var count = Convert.ToInt64(await cmd.ExecuteScalarAsync());
    return Results.Ok(new { admin = count > 0 });
});

app.MapPost("/api/auth/admin-setup", async (LoginRequest req) =>
{
    await using var conn = new MySqlConnection(connStr);
    await conn.OpenAsync();
    // 이미 유저가 있으면 거부
    await using (var check = new MySqlCommand("SELECT COUNT(*) FROM users", conn))
    {
        var count = Convert.ToInt64(await check.ExecuteScalarAsync());
        if (count > 0)
            return Results.Conflict(new { message = "이미 사용자가 존재합니다." });
    }

    var hash = BCrypt.Net.BCrypt.HashPassword(req.Password);
    await using (var insert = new MySqlCommand("INSERT INTO users (username, password_hash, role) VALUES (@u, @p, 'admin')", conn))
    {
        insert.Parameters.AddWithValue("@u", req.Id);
        insert.Parameters.AddWithValue("@p", hash);
        await insert.ExecuteNonQueryAsync();
    }
    return Results.Ok(new { ok = true });
});

app.MapPost("/api/auth/login", async (LoginRequest req) =>
{
    await using var conn = new MySqlConnection(connStr);
    await conn.OpenAsync();
    await using var cmd = new MySqlCommand("SELECT username, password_hash, role FROM users WHERE username=@u", conn);
    cmd.Parameters.AddWithValue("@u", req.Id);
    await using var reader = await cmd.ExecuteReaderAsync();
    if (!await reader.ReadAsync())
        return Results.Unauthorized();

    var user = reader.GetString("username");
    var hash = reader.GetString("password_hash");
    var role = reader.GetString("role");

    if (!BCrypt.Net.BCrypt.Verify(req.Password, hash))
        return Results.Unauthorized();

    var token = "demo-token"; // TODO: JWT로 교체
    return Results.Ok(new { token, user = new { id = user, role } });
});

app.MapPost("/api/auth/signup", async (LoginRequest req) =>
{
    await using var conn = new MySqlConnection(connStr);
    await conn.OpenAsync();

    // 관리자 존재 여부 확인 (관리자가 없으면 일반 가입 금지)
    await using (var adminCheck = new MySqlCommand("SELECT COUNT(*) FROM users WHERE role='admin'", conn))
    {
        var ac = Convert.ToInt64(await adminCheck.ExecuteScalarAsync());
        if (ac == 0)
            return Results.Conflict(new { message = "관리자 계정이 아직 없습니다." });
    }

    // 아이디 중복 확인
    await using (var dup = new MySqlCommand("SELECT COUNT(*) FROM users WHERE username=@u", conn))
    {
        dup.Parameters.AddWithValue("@u", req.Id);
        var cnt = Convert.ToInt64(await dup.ExecuteScalarAsync());
        if (cnt > 0)
            return Results.Conflict(new { message = "이미 존재하는 아이디입니다." });
    }

    var hash = BCrypt.Net.BCrypt.HashPassword(req.Password);
    await using (var ins = new MySqlCommand("INSERT INTO users (username, password_hash, role) VALUES (@u, @p, 'user')", conn))
    {
        ins.Parameters.AddWithValue("@u", req.Id);
        ins.Parameters.AddWithValue("@p", hash);
        await ins.ExecuteNonQueryAsync();
    }
    return Results.Ok(new { ok = true });
});

app.MapPost("/api/math/add", (AddRequest req) =>
{
    // 간단한 합 계산. 유효성 체크는 최소화(숫자 파싱은 모델 바인딩에서 처리)
    var sum = req.A + req.B;
    return Results.Ok(new { sum });
});

app.MapGet("/api/site/settings", async () =>
{
    await using var conn = new MySqlConnection(connStr);
    await conn.OpenAsync();
    await using var cmd = new MySqlCommand("SELECT svalue FROM settings WHERE skey='adminColor'", conn);
    var color = (string?)await cmd.ExecuteScalarAsync() ?? "#22c55e";
    return Results.Ok(new { adminColor = color });
});

app.MapPut("/api/site/settings", async (HttpRequest http, SiteSettings body) =>
{
    // 간단한 보호: 헤더 x-role 이 admin 이어야 함 (데모용)
    var role = http.Headers["x-role"].ToString();
    if (!string.Equals(role, "admin", StringComparison.OrdinalIgnoreCase))
        return Results.StatusCode(StatusCodes.Status403Forbidden);

    var color = body.AdminColor ?? "#22c55e";
    await using var conn = new MySqlConnection(connStr);
    await conn.OpenAsync();
    await using var up = new MySqlCommand("REPLACE INTO settings (skey, svalue) VALUES ('adminColor', @v)", conn);
    up.Parameters.AddWithValue("@v", color);
    await up.ExecuteNonQueryAsync();
    return Results.Ok(new { adminColor = color });
});

// 관리자 전용: 간단한 헤더 체크로 보호(x-role: admin)
static bool IsAdmin(HttpRequest http) =>
    string.Equals(http.Headers["x-role"].ToString(), "admin", StringComparison.OrdinalIgnoreCase);

// Crawler job APIs
app.MapGet("/api/crawler/jobs", async () =>
{
    await using var conn = new MySqlConnection(connStr);
    await conn.OpenAsync();
    var sql = "SELECT id, url, cron, enabled, last_run, next_run FROM crawler_jobs ORDER BY id DESC";
    await using var cmd = new MySqlCommand(sql, conn);
    await using var reader = await cmd.ExecuteReaderAsync();
    var list = new List<object>();
    while (await reader.ReadAsync())
    {
        list.Add(new
        {
            id = reader.GetInt32("id"),
            url = reader.GetString("url"),
            cron = reader.GetString("cron"),
            enabled = reader.GetBoolean("enabled"),
            last_run = reader["last_run"] is DBNull ? (DateTime?)null : reader.GetDateTime("last_run"),
            next_run = reader["next_run"] is DBNull ? (DateTime?)null : reader.GetDateTime("next_run"),
        });
    }
    return Results.Ok(list);
});

app.MapPost("/api/crawler/jobs", async (HttpRequest http, CrawlerJobCreate body) =>
{
    if (!IsAdmin(http)) return Results.StatusCode(StatusCodes.Status403Forbidden);
    // Validate cron
    try { CronExpression.Parse(body.cron); }
    catch { return Results.BadRequest(new { message = "잘못된 크론 표현식" }); }

    await using var conn = new MySqlConnection(connStr);
    await conn.OpenAsync();
    DateTimeOffset now = DateTimeOffset.UtcNow;
    DateTimeOffset? next = CronExpression.Parse(body.cron).GetNextOccurrence(now, TimeZoneInfo.Utc);
    await using var cmd = new MySqlCommand("INSERT INTO crawler_jobs(url, cron, enabled, last_run, next_run) VALUES (@u, @c, @e, NULL, @n)", conn);
    cmd.Parameters.AddWithValue("@u", body.url);
    cmd.Parameters.AddWithValue("@c", body.cron);
    cmd.Parameters.AddWithValue("@e", body.enabled);
    cmd.Parameters.AddWithValue("@n", (object?)next?.UtcDateTime ?? DBNull.Value);
    await cmd.ExecuteNonQueryAsync();
    var id = (int)cmd.LastInsertedId;
    return Results.Ok(new { id });
});

app.MapPut("/api/crawler/jobs/{id:int}", async (HttpRequest http, int id, CrawlerJobUpdate body) =>
{
    if (!IsAdmin(http)) return Results.StatusCode(StatusCodes.Status403Forbidden);
    // Validate cron if provided
    if (!string.IsNullOrWhiteSpace(body.cron))
    {
        try { CronExpression.Parse(body.cron!); }
        catch { return Results.BadRequest(new { message = "잘못된 크론 표현식" }); }
    }
    await using var conn = new MySqlConnection(connStr);
    await conn.OpenAsync();
    // Build dynamic update
    var sets = new List<string>();
    if (!string.IsNullOrWhiteSpace(body.url)) sets.Add("url=@u");
    if (!string.IsNullOrWhiteSpace(body.cron)) sets.Add("cron=@c");
    if (body.enabled.HasValue) sets.Add("enabled=@e");
    if (sets.Count == 0) return Results.BadRequest(new { message = "변경 항목 없음" });
    var sql = $"UPDATE crawler_jobs SET {string.Join(",", sets)} WHERE id=@id";
    await using var cmd = new MySqlCommand(sql, conn);
    cmd.Parameters.AddWithValue("@id", id);
    if (!string.IsNullOrWhiteSpace(body.url)) cmd.Parameters.AddWithValue("@u", body.url);
    if (!string.IsNullOrWhiteSpace(body.cron)) cmd.Parameters.AddWithValue("@c", body.cron);
    if (body.enabled.HasValue) cmd.Parameters.AddWithValue("@e", body.enabled.Value);
    await cmd.ExecuteNonQueryAsync();

    // Recompute next_run if cron changed or enabling
    if (!string.IsNullOrWhiteSpace(body.cron) || (body.enabled ?? false))
    {
        DateTimeOffset now = DateTimeOffset.UtcNow;
        var cronStr = body.cron;
        if (string.IsNullOrWhiteSpace(cronStr))
        {
            await using var get = new MySqlCommand("SELECT cron FROM crawler_jobs WHERE id=@id", conn);
            get.Parameters.AddWithValue("@id", id);
            cronStr = (string?)await get.ExecuteScalarAsync();
        }
        if (!string.IsNullOrWhiteSpace(cronStr))
        {
            var next = CronExpression.Parse(cronStr!).GetNextOccurrence(now, TimeZoneInfo.Utc);
            await using var up = new MySqlCommand("UPDATE crawler_jobs SET next_run=@n WHERE id=@id", conn);
            up.Parameters.AddWithValue("@id", id);
            up.Parameters.AddWithValue("@n", (object?)next?.UtcDateTime ?? DBNull.Value);
            await up.ExecuteNonQueryAsync();
        }
    }
    return Results.Ok(new { ok = true });
});

app.MapDelete("/api/crawler/jobs/{id:int}", async (HttpRequest http, int id) =>
{
    if (!IsAdmin(http)) return Results.StatusCode(StatusCodes.Status403Forbidden);
    await using var conn = new MySqlConnection(connStr);
    await conn.OpenAsync();
    await using var cmd = new MySqlCommand("DELETE FROM crawler_jobs WHERE id=@id", conn);
    cmd.Parameters.AddWithValue("@id", id);
    var n = await cmd.ExecuteNonQueryAsync();
    return n > 0 ? Results.Ok(new { ok = true }) : Results.NotFound();
});

app.MapPost("/api/crawler/jobs/{id:int}/run", async (HttpRequest http, int id) =>
{
    if (!IsAdmin(http)) return Results.StatusCode(StatusCodes.Status403Forbidden);
    // Mark next_run=UTC_NOW to run ASAP
    await using var conn = new MySqlConnection(connStr);
    await conn.OpenAsync();
    await using var cmd = new MySqlCommand("UPDATE crawler_jobs SET next_run=@n WHERE id=@id", conn);
    cmd.Parameters.AddWithValue("@id", id);
    cmd.Parameters.AddWithValue("@n", DateTime.UtcNow);
    await cmd.ExecuteNonQueryAsync();
    return Results.Ok(new { queued = true });
});

app.MapGet("/api/crawler/results", async (int? jobId, int page = 1, int pageSize = 100) =>
{
    if (page < 1) page = 1;
    var allowed = new[] { 100, 500, 1000, 5000, 10000 };
    if (!allowed.Contains(pageSize)) pageSize = 100;

    await using var conn = new MySqlConnection(connStr);
    await conn.OpenAsync();

    // total count
    var countSql = jobId.HasValue ? "SELECT COUNT(*) FROM crawler_results WHERE job_id=@j" : "SELECT COUNT(*) FROM crawler_results";
    await using var countCmd = new MySqlCommand(countSql, conn);
    if (jobId.HasValue) countCmd.Parameters.AddWithValue("@j", jobId.Value);
    var total = Convert.ToInt64(await countCmd.ExecuteScalarAsync());

    var offset = (page - 1) * pageSize;
    var sql = jobId.HasValue
        ? "SELECT id, job_id, url, fetched_at FROM crawler_results WHERE job_id=@j ORDER BY id DESC LIMIT @limit OFFSET @offset"
        : "SELECT id, job_id, url, fetched_at FROM crawler_results ORDER BY id DESC LIMIT @limit OFFSET @offset";
    await using var cmd = new MySqlCommand(sql, conn);
    if (jobId.HasValue) cmd.Parameters.AddWithValue("@j", jobId.Value);
    cmd.Parameters.AddWithValue("@limit", pageSize);
    cmd.Parameters.AddWithValue("@offset", offset);

    await using var reader = await cmd.ExecuteReaderAsync();
    var list = new List<object>();
    while (await reader.ReadAsync())
    {
        list.Add(new
        {
            id = reader.GetInt32("id"),
            job_id = reader.GetInt32("job_id"),
            url = reader.GetString("url"),
            fetched_at = reader.GetDateTime("fetched_at"),
        });
    }
    return Results.Ok(new { items = list, total, page, pageSize });
});

app.MapGet("/api/crawler/results/{id:int}", async (int id) =>
{
    await using var conn = new MySqlConnection(connStr);
    await conn.OpenAsync();
    var sql = "SELECT id, job_id, url, fetched_at, content FROM crawler_results WHERE id=@id";
    await using var cmd = new MySqlCommand(sql, conn);
    cmd.Parameters.AddWithValue("@id", id);
    await using var reader = await cmd.ExecuteReaderAsync();
    if (!await reader.ReadAsync()) return Results.NotFound();
    return Results.Ok(new
    {
        id = reader.GetInt32("id"),
        job_id = reader.GetInt32("job_id"),
        url = reader.GetString("url"),
        fetched_at = reader.GetDateTime("fetched_at"),
        content = reader.GetString("content"),
    });
});

app.Run();

public record LoginRequest([
    property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("password")] string Password);

public record AddRequest([
    property: JsonPropertyName("a")] double A,
    [property: JsonPropertyName("b")] double B);

public record SiteSettings([
    property: JsonPropertyName("adminColor")] string? AdminColor);

public record CrawlerJobCreate(string url, string cron, bool enabled);
public record CrawlerJobUpdate(string? url, string? cron, bool? enabled);

// Background crawler service (simple cron-based scheduler)
public sealed class CrawlerService : BackgroundService
{
    private readonly string _connStr;
    private readonly IHttpClientFactory _httpClientFactory;

    public CrawlerService(string connStr, IHttpClientFactory httpClientFactory)
    {
        _connStr = connStr;
        _httpClientFactory = httpClientFactory;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var timer = new PeriodicTimer(TimeSpan.FromSeconds(30));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try { await CheckAndRunDueJobs(stoppingToken); }
            catch { /* swallow to keep service alive */ }
        }
    }

    private async Task CheckAndRunDueJobs(CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        List<(int id, string url, string cron)> due = new();
        await using (var conn = new MySqlConnection(_connStr))
        {
            await conn.OpenAsync(ct);
            var sql = "SELECT id, url, cron FROM crawler_jobs WHERE enabled=1 AND (next_run IS NULL OR next_run <= @now)";
            await using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@now", now);
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                due.Add((reader.GetInt32("id"), reader.GetString("url"), reader.GetString("cron")));
            }
        }

        foreach (var job in due)
        {
            _ = Task.Run(() => RunJobAsync(job.id, job.url, job.cron, ct), ct);
        }
    }

    private async Task RunJobAsync(int id, string url, string cron, CancellationToken ct)
    {
        var client = _httpClientFactory.CreateClient();
        client.Timeout = TimeSpan.FromSeconds(20);
        client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("VueHomeCrawler", "0.1"));

        DateTimeOffset now = DateTimeOffset.UtcNow;
        string content = string.Empty;
        try
        {
            content = await client.GetStringAsync(url, ct);
        }
        catch (Exception ex)
        {
            content = $"ERROR: {ex.GetType().Name}: {ex.Message}";
        }

        DateTimeOffset? next = null;
        try { next = CronExpression.Parse(cron).GetNextOccurrence(now, TimeZoneInfo.Utc); }
        catch { /* invalid cron: keep null */ }

        await using var conn = new MySqlConnection(_connStr);
        await conn.OpenAsync(ct);
        await using (var tx = await conn.BeginTransactionAsync(ct))
        {
            // Save result
            await using (var insert = new MySqlCommand("INSERT INTO crawler_results(job_id, url, fetched_at, content) VALUES (@j,@u,@t,@c)", conn, (MySqlTransaction)tx))
            {
                insert.Parameters.AddWithValue("@j", id);
                insert.Parameters.AddWithValue("@u", url);
                insert.Parameters.AddWithValue("@t", now.UtcDateTime);
                insert.Parameters.AddWithValue("@c", content);
                await insert.ExecuteNonQueryAsync(ct);
            }
            // Update job schedule
            await using (var update = new MySqlCommand("UPDATE crawler_jobs SET last_run=@lr, next_run=@nr WHERE id=@id", conn, (MySqlTransaction)tx))
            {
                update.Parameters.AddWithValue("@id", id);
                update.Parameters.AddWithValue("@lr", now.UtcDateTime);
                update.Parameters.AddWithValue("@nr", (object?)next?.UtcDateTime ?? DBNull.Value);
                await update.ExecuteNonQueryAsync(ct);
            }
            await tx.CommitAsync(ct);
        }
    }
}
