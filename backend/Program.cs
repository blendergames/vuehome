using System.Text.Json.Serialization;
using MySqlConnector;
using BCrypt.Net;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.UseUrls("http://0.0.0.0:5080");

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddCors(options =>
{
    options.AddPolicy("ViteDev", policy =>
        policy.AllowAnyOrigin()
              .AllowAnyHeader()
              .AllowAnyMethod());
});

var app = builder.Build();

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

app.Run();

public record LoginRequest([
    property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("password")] string Password);

public record AddRequest([
    property: JsonPropertyName("a")] double A,
    [property: JsonPropertyName("b")] double B);

public record SiteSettings([
    property: JsonPropertyName("adminColor")] string? AdminColor);
