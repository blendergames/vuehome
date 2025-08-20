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

await EnsureUsersTableAsync(connStr);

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

app.MapPost("/api/math/add", (AddRequest req) =>
{
    // 간단한 합 계산. 유효성 체크는 최소화(숫자 파싱은 모델 바인딩에서 처리)
    var sum = req.A + req.B;
    return Results.Ok(new { sum });
});

app.Run();

public record LoginRequest([
    property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("password")] string Password);

public record AddRequest([
    property: JsonPropertyName("a")] double A,
    [property: JsonPropertyName("b")] double B);
