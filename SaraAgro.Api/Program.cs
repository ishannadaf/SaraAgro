
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

using SaraAgro.Api.Authentication;
using SaraAgro.Api.Data;
using SaraAgro.Api.Middleware;
using SaraAgro.Api.Interfaces.Authentication;
using SaraAgro.Api.Interfaces.Billing;
using SaraAgro.Api.Interfaces.Client;
using SaraAgro.Api.Interfaces.Customer;
using SaraAgro.Api.Interfaces.Expenses;
using SaraAgro.Api.Interfaces.MilkDistribution;
using SaraAgro.Api.Interfaces.Otp;
using SaraAgro.Api.Interfaces.RateGroup;
using SaraAgro.Api.Interfaces.RateMaster;
using SaraAgro.Api.Interfaces.Reports;
using SaraAgro.Api.Interfaces.Sms;

using SaraAgro.Api.Services;
using SaraAgro.Api.Services.Authentication;
using SaraAgro.Api.Services.Billing;
using SaraAgro.Api.Services.Client;
using SaraAgro.Api.Services.Customer;
using SaraAgro.Api.Services.Expenses;
using SaraAgro.Api.Services.MilkDistribution;
using SaraAgro.Api.Services.Otp;
using SaraAgro.Api.Services.RateGroup;
using SaraAgro.Api.Services.RateMaster;
using SaraAgro.Api.Services.Reports;
using SaraAgro.Api.Services.Sms;

var builder = WebApplication.CreateBuilder(args);

// =========================================================
// DATABASE
// =========================================================

var connectionString =
    builder.Configuration.GetConnectionString("DefaultConnection");

if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "Database connection string 'DefaultConnection' is not configured.");
}

builder.Services.AddDbContext<SaraAgroDbContext>(options =>
{
    options.UseMySql(
        connectionString,
        ServerVersion.AutoDetect(connectionString));
});

// =========================================================
// JWT SETTINGS
// =========================================================

builder.Services
    .AddOptions<JwtSettings>()
    .Bind(builder.Configuration.GetSection(JwtSettings.SectionName))
    .Validate(
        settings =>
        {
            try
            {
                settings.Validate();
                return true;
            }
            catch
            {
                return false;
            }
        },
        "JWT configuration is invalid. Check Issuer, Audience, SecretKey and token expiration settings.")
    .ValidateOnStart();

var jwtSettings =
    builder.Configuration
        .GetSection(JwtSettings.SectionName)
        .Get<JwtSettings>()
    ?? throw new InvalidOperationException(
        "JWT settings are missing from configuration.");

jwtSettings.Validate();

// =========================================================
// AUTHENTICATION
// =========================================================

builder.Services.AddAuthentication(
    JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.RequireHttpsMetadata =
            !builder.Environment.IsDevelopment();

        options.SaveToken = false;

        options.TokenValidationParameters =
            new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = jwtSettings.Issuer,

                ValidateAudience = true,
                ValidAudience = jwtSettings.Audience,

                ValidateLifetime = true,

                ValidateIssuerSigningKey = true,

                IssuerSigningKey =
                    new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(
                            jwtSettings.SecretKey)),

                ValidAlgorithms =
                    new[] { SecurityAlgorithms.HmacSha256 },

                ClockSkew =
                    TimeSpan.FromSeconds(30)
            };
    });

builder.Services.AddAuthorization();

// =========================================================
// APPLICATION SERVICES
// =========================================================

// Authentication
builder.Services.AddScoped<
    IAuthenticationService,
    AuthenticationService>();

builder.Services.AddScoped<PasswordService>();

builder.Services.AddScoped<
    IJwtTokenService,
    JwtTokenService>();

// Client
builder.Services.AddScoped<
    IClientService,
    ClientService>();

// OTP / SMS
builder.Services.AddScoped<
    IOtpService,
    OtpService>();

builder.Services.AddScoped<
    ISmsService,
    SmsService>();

builder.Services.Configure<OtpSettings>(
    builder.Configuration.GetSection("OtpSettings"));

// Rate Master
builder.Services.AddScoped<
    IRateMasterService,
    RateMasterService>();

// Rate Group
builder.Services.AddScoped<
    IRateGroupService,
    RateGroupService>();

// Customers
builder.Services.AddScoped<
    ICustomerService,
    CustomerService>();

// Milk Distribution
builder.Services.AddScoped<
    IMilkDistributionService,
    MilkDistributionService>();

// Billing
builder.Services.AddScoped<
    IBillingService,
    BillingService>();

// Expenses
builder.Services.AddScoped<
    IExpenseService,
    ExpenseService>();

// Reports
builder.Services.AddScoped<
    IReportsService,
    ReportsService>();

builder.Services.AddScoped<ReportPdfService>();

builder.Services.AddHostedService<
    RefreshTokenCleanupService>();

// =========================================================
// CONTROLLERS
// =========================================================

builder.Services.AddControllers();

// =========================================================
// SWAGGER / OPENAPI
// =========================================================

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddOpenApi();

// =========================================================
// HEALTH CHECKS
// =========================================================

builder.Services.AddHealthChecks()
    .AddDbContextCheck<SaraAgroDbContext>(
        name: "database");

// =========================================================
// BUILD APPLICATION
// =========================================================

var app = builder.Build();

// =========================================================
// DEVELOPMENT DOCUMENTATION
// =========================================================

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    app.MapOpenApi();
}

// =========================================================
// REQUEST PIPELINE
// =========================================================
app.UseMiddleware<GlobalExceptionMiddleware>();
app.UseAuthentication();

app.UseAuthorization();

// =========================================================
// ROUTES
// =========================================================

app.MapControllers();

// =========================================================
// HEALTH ENDPOINTS
// =========================================================

app.MapHealthChecks("/health");

app.MapGet("/", () => Results.Ok(new
{
    service = "SaraAgro.Api",
    status = "running",
    environment = app.Environment.EnvironmentName
}));

// =========================================================
// START APPLICATION
// =========================================================

app.Run();
