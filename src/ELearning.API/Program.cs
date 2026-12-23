using System.Text;
using System.Text.Json.Serialization;
using ELearning.API.Middleware;
using ELearning.API.Services;
using ELearning.Application;
using ELearning.Application.Common.Interfaces;
using ELearning.Infrastructure;
using ELearning.Infrastructure.Persistence;
using ELearning.Infrastructure.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();

builder.Services.AddControllers().AddJsonOptions(o =>
    o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddOpenApi();

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

// ---- Upload size ----
var maxUploadBytes = builder.Configuration.GetValue<long?>("Upload:MaxFileSizeMb") * 1024 * 1024 ?? 3072L * 1024 * 1024;
builder.WebHost.ConfigureKestrel(o => o.Limits.MaxRequestBodySize = maxUploadBytes);
builder.Services.Configure<IISServerOptions>(o => o.MaxRequestBodySize = maxUploadBytes);
builder.Services.Configure<FormOptions>(o => o.MultipartBodyLengthLimit = maxUploadBytes);

// ---- Giới hạn số upload chạy đồng thời ----
// Upload file lớn chiếm nhiều đĩa / băng thông; chỉ cho chạy vài cái cùng lúc, các cái sau xếp hàng chờ
// để những API khác của người dùng vẫn phản hồi nhanh. Hàng chờ đầy thì trả 429.
var maxConcurrentUploads = builder.Configuration.GetValue<int?>("Upload:MaxConcurrent") ?? 2;
var uploadQueueLimit = builder.Configuration.GetValue<int?>("Upload:QueueLimit") ?? 20;
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddConcurrencyLimiter("uploads", c =>
    {
        c.PermitLimit = Math.Max(1, maxConcurrentUploads);
        c.QueueLimit = Math.Max(0, uploadQueueLimit);
        c.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
    });
});

// ---- JWT ----
var jwt = builder.Configuration.GetSection("Jwt").Get<JwtSettings>()
          ?? throw new InvalidOperationException("Thiếu cấu hình Jwt.");
if (jwt.Key.Length < 32)
    throw new InvalidOperationException("Jwt:Key phải dài tối thiểu 32 ký tự.");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwt.Issuer,
            ValidAudience = jwt.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
            ClockSkew = TimeSpan.FromMinutes(1),
            NameClaimType = JwtClaims.Name,
            RoleClaimType = JwtClaims.Role
        };
        o.MapInboundClaims = false; // giữ nguyên tên claim ngắn ("sub", "role"...)

        // <video>/<img>/<a> không gửi được header Authorization,
        // nên endpoint tải file cho phép truyền token qua ?access_token=
        o.Events = new JwtBearerEvents
        {
            OnMessageReceived = ctx =>
            {
                var path = ctx.HttpContext.Request.Path;
                var isFileRequest =
                    (path.StartsWithSegments("/api/documents")
                        && path.Value!.EndsWith("/file", StringComparison.OrdinalIgnoreCase))
                    || (path.StartsWithSegments("/api/training-plans")
                        && path.Value!.Contains("/attachments/", StringComparison.OrdinalIgnoreCase));
                if (isFileRequest && ctx.Request.Query.TryGetValue("access_token", out var token))
                {
                    ctx.Token = token;
                }
                return Task.CompletedTask;
            }
        };
    });
builder.Services.AddAuthorization();

// ---- CORS (chỉ cần khi frontend không dùng proxy của Vite) ----
var origins = builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? Array.Empty<string>();
builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

// Tạo DB + dữ liệu mẫu
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
    await DbSeeder.SeedAsync(db, hasher);
}

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
    app.MapOpenApi(); // /openapi/v1.json

// Phục vụ giao diện Vue (client/dist chép vào wwwroot) cùng cổng với API
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.MapControllers();

// Đường dẫn của vue-router (history mode) -> trả index.html; /api/* không bị bắt để API sai đường dẫn vẫn trả 404
app.MapFallbackToFile("{*path:regex(^(?!api/).*$)}", "index.html");

app.Run();
