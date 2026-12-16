using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Text.Json.Serialization;
using DbptcSpms.Api.Configuration;
using DbptcSpms.Api.Data;
using DbptcSpms.Api.Exceptions;
using DbptcSpms.Api.Middleware;
using DbptcSpms.Api.Security;
using DbptcSpms.Api.Services.Admin;
using DbptcSpms.Api.Services.AssetMgmt;
using DbptcSpms.Api.Services.Auth;
using DbptcSpms.Api.Services.Org;
using DbptcSpms.Api.Services.Planning;
using DbptcSpms.Api.Services.Reporting;
using DbptcSpms.Api.Services.Store;
using DbptcSpms.Api.Services.System;
using DbptcSpms.Api.Services.Workflow;
using DbptcSpms.Api.Services.Workshop;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<PolicyOptions>(builder.Configuration.GetSection(PolicyOptions.SectionName));
builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection(JwtOptions.SectionName));
builder.Services.Configure<CorsOptions>(builder.Configuration.GetSection(CorsOptions.SectionName));
builder.Services.Configure<SeedOptions>(builder.Configuration.GetSection(SeedOptions.SectionName));

if (!builder.Environment.IsEnvironment("Testing"))
{
    builder.Services.AddDbContext<AppDbContext>(options =>
        options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));
}

builder.Services.AddHttpContextAccessor();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.AddScoped<JwtTokenService>();
builder.Services.AddScoped<CurrentUserService>();
builder.Services.AddScoped<AuditLogService>();
builder.Services.AddScoped<NotificationService>();
builder.Services.AddScoped<SecurityPolicyService>();
builder.Services.AddScoped<SecurityAdminService>();
builder.Services.AddScoped<SystemLockService>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<DepartmentService>();
builder.Services.AddScoped<StreamService>();
builder.Services.AddScoped<UserService>();
builder.Services.AddScoped<DepartmentHeadChangeService>();
builder.Services.AddScoped<ItemCatalogService>();
builder.Services.AddScoped<ShelfService>();
builder.Services.AddScoped<InventoryService>();
builder.Services.AddScoped<StockLedgerService>();
builder.Services.AddScoped<GoodsReceivingService>();
builder.Services.AddScoped<GoodsIssuingService>();
builder.Services.AddScoped<RequisitionService>();
builder.Services.AddScoped<WorkflowConfigService>();
builder.Services.AddScoped<ApprovalWorkflowService>();
builder.Services.AddScoped<PurchaseRequisitionService>();
builder.Services.AddScoped<AssetService>();
builder.Services.AddScoped<MaintenanceService>();
builder.Services.AddScoped<AssetFinanceService>();
builder.Services.AddScoped<StockTakingService>();
builder.Services.AddScoped<TechnicalInspectionService>();
builder.Services.AddScoped<DisposalService>();
builder.Services.AddScoped<EmployeeClearanceService>();
builder.Services.AddScoped<WorkshopService>();
builder.Services.AddScoped<ConsumablePlanningService>();
builder.Services.AddScoped<ReportService>();
builder.Services.AddScoped<PdfReportService>();

var jwtOptions = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();
var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.Secret));

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtOptions.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = signingKey,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var tokenType = context.Principal?.FindFirst(JwtTokenService.TokenTypeClaim)?.Value;
                if (tokenType != JwtTokenService.AccessTokenType)
                {
                    context.Fail("Invalid token type for API authorization");
                    return;
                }

                var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
                var jti = context.Principal?.FindFirst(JwtRegisteredClaimNames.Jti)?.Value;
                if (!string.IsNullOrWhiteSpace(jti)
                    && await db.RevokedTokens.AnyAsync(t => t.TokenJti == jti, context.HttpContext.RequestAborted))
                {
                    context.Fail("Token has been revoked");
                    return;
                }

                var rawId = context.Principal?.FindFirst("uid")?.Value
                    ?? context.Principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (!long.TryParse(rawId, out var userId))
                {
                    context.Fail("Invalid user identifier claim");
                    return;
                }

                var userStatus = await db.Users.AsNoTracking()
                    .Where(u => u.Id == userId)
                    .Select(u => new { u.Active, u.IsLocked })
                    .FirstOrDefaultAsync(context.HttpContext.RequestAborted);
                if (userStatus is null || !userStatus.Active || userStatus.IsLocked)
                {
                    context.Fail("User account is inactive or locked");
                }
            },
            OnChallenge = async context =>
            {
                context.HandleResponse();
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsJsonAsync(new ApiError(
                    DateTimeOffset.UtcNow,
                    StatusCodes.Status401Unauthorized,
                    "Unauthorized",
                    "Authentication is required to access this resource",
                    context.Request.Path));
            },
            OnForbidden = async context =>
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                await context.Response.WriteAsJsonAsync(new ApiError(
                    DateTimeOffset.UtcNow,
                    StatusCodes.Status403Forbidden,
                    "Forbidden",
                    "You do not have permission to perform this action",
                    context.Request.Path));
            }
        };
    });

builder.Services.AddAuthorization();

var corsOptions = builder.Configuration.GetSection(CorsOptions.SectionName).Get<CorsOptions>() ?? new CorsOptions();
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.WithOrigins(corsOptions.AllowedOrigins)
              .WithMethods("GET", "POST", "PUT", "PATCH", "DELETE", "OPTIONS")
              .WithHeaders("Authorization", "Content-Type", "X-Requested-With")
              .AllowCredentials());
});

builder.Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "DBPTC Store and Property Management System API",
        Version = "v1",
        Description = "ASP.NET Core 8 REST API for Debre Birhan Polytechnic College Store and Property Management System"
    });
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter JWT Bearer token"
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
    var xmlFile = $"{typeof(Program).Assembly.GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
    {
        c.IncludeXmlComments(xmlPath);
    }
});

var app = builder.Build();

if (!app.Environment.IsEnvironment("Testing"))
{
    try
    {
        await DbInitializer.InitializeAsync(app.Services);
    }
    catch (Exception ex) when (app.Environment.IsDevelopment())
    {
        app.Logger.LogWarning(ex, "Database initialization skipped because PostgreSQL is not ready yet.");
    }
}

app.UseExceptionHandler();

if (app.Environment.IsDevelopment() || app.Environment.IsEnvironment("Testing"))
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<PasswordChangeEnforcementMiddleware>();
app.UseMiddleware<SystemLockEnforcementMiddleware>();
app.MapControllers();

app.Run();

public partial class Program;
