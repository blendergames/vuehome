using System.Text.Json.Serialization;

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

app.UseCors("ViteDev");

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapGet("/api/health", () => Results.Ok(new { status = "ok" }));

app.MapPost("/api/auth/login", (LoginRequest req) =>
{
    // Demo 인증: 실제로는 DB/IDP/JWT 발급 로직으로 교체
    if (string.Equals(req.Id, "admin", StringComparison.OrdinalIgnoreCase)
        && req.Password == "codexcli")
    {
        var user = new { id = req.Id, name = "관리자" };
        var token = "demo-token"; // TODO: JWT로 교체
        return Results.Ok(new { token, user });
    }
    return Results.Unauthorized();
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
