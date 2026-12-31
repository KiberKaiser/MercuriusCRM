using System.Security.Claims;
using System.Text;
using Crm.Api.Common;
using Crm.Api.Data;
using Crm.Api.Domain.Entities;
using Crm.Api.Features;
using Crm.Api.Features.Chats;
using Crm.Api.Features.Expenses;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("Crm")
    ?? $"Data Source={Path.Combine(builder.Environment.ContentRootPath, "App_Data", "crm.db")}";
Directory.CreateDirectory(Path.Combine(builder.Environment.ContentRootPath, "App_Data"));

builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlite(connectionString));
builder.Services.AddScoped<IExpenseService, ExpenseService>();
builder.Services.AddDataProtection();
builder.Services.AddSingleton(new HttpClient { Timeout = TimeSpan.FromSeconds(20) });
builder.Services.AddSingleton<ITelegramBotApi, TelegramBotApi>();
builder.Services.AddSingleton<TelegramMessageProcessor>();
builder.Services.AddHostedService<TelegramPollingService>();
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddIdentityCore<AppUser>(options =>
{
    options.Password.RequiredLength = 12;
    options.Password.RequireDigit = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireNonAlphanumeric = true;
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
})
.AddEntityFrameworkStores<AppDbContext>()
.AddSignInManager()
.AddDefaultTokenProviders();

var signingKey = builder.Configuration["Jwt:SigningKey"];
if (string.IsNullOrWhiteSpace(signingKey) && builder.Environment.IsDevelopment())
    signingKey = Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(48));
if (string.IsNullOrWhiteSpace(signingKey) || Encoding.UTF8.GetByteCount(signingKey) < 32)
    throw new InvalidOperationException("Set Jwt:SigningKey to at least 32 bytes before starting the API.");
builder.Configuration["Jwt:SigningKey"] = signingKey;

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidIssuer = "MercuriusCRM",
        ValidateAudience = true,
        ValidAudience = "MercuriusCRM",
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
        ValidateLifetime = true,
        ClockSkew = TimeSpan.FromSeconds(30),
    };
    options.Events = new JwtBearerEvents
    {
        OnTokenValidated = async context =>
        {
            var principal = context.Principal;
            var userId = principal?.FindFirstValue(ClaimTypes.NameIdentifier);
            var workspaceId = principal?.FindFirstValue("workspace_id");
            if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(workspaceId))
            {
                context.Fail("The account is no longer active.");
                return;
            }

            var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
            var securityStamp = await db.Users.AsNoTracking()
                .Where(user => user.Id == userId && user.WorkspaceId == workspaceId)
                .Select(user => user.SecurityStamp)
                .SingleOrDefaultAsync(context.HttpContext.RequestAborted);
            if (securityStamp is null)
            {
                context.Fail("The account is no longer active.");
                return;
            }

            var tokenStamp = principal!.FindFirstValue("security_stamp");
            if (tokenStamp is not null && !string.Equals(tokenStamp, securityStamp, StringComparison.Ordinal))
                context.Fail("The account credentials have changed.");
        },
    };
});
builder.Services.AddAuthorization();
builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.Converters.Add(new UtcDateTimeJsonConverter()));
builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy
    .WithOrigins("http://localhost:5173", "http://localhost:5174")
    .AllowAnyHeader()
    .AllowAnyMethod()));

var app = builder.Build();
await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
    await db.Database.ExecuteSqlRawAsync("PRAGMA journal_mode=WAL;");
}
if (app.Environment.IsDevelopment()) app.MapOpenApi();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.MapCrmEndpoints();
app.Run();

public partial class Program { }