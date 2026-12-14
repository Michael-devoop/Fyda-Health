<<<<<<< HEAD
using FydaHealth.Api.Data;
using Microsoft.EntityFrameworkCore;
using FydaHealth.Api.Modules.Facilities.Services;
using FydaHealth.Api.Modules.Staff.Services;
using FydaHealth.Api.Modules.Administration.Services;
using FydaHealth.Api.Modules.Administration.Models;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();
=======
using System.Text;
using FaydHealth.Api.Configuration;
using FaydHealth.Api.Modules.IdentityConsent.Integrations.Fayda;
using FaydHealth.Api.Modules.IdentityConsent.Services;
using FaydHealth.Api.Shared.Auditing;
using FaydHealth.Api.Shared.Authorization;
using FaydHealth.Api.Shared.Authorization.Consent;
using FaydHealth.Api.Shared.Notifications;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

var jwtIssuer = builder.Configuration["Jwt:Issuer"];
var jwtAudience = builder.Configuration["Jwt:Audience"];
var jwtSigningKey = builder.Configuration["Jwt:SigningKey"];
if (string.IsNullOrWhiteSpace(jwtIssuer) ||
    string.IsNullOrWhiteSpace(jwtAudience) ||
    string.IsNullOrWhiteSpace(jwtSigningKey) ||
    Encoding.UTF8.GetByteCount(jwtSigningKey) < 32)
{
    throw new InvalidOperationException("Configure Jwt:Issuer, Jwt:Audience, and a Jwt:SigningKey of at least 32 bytes using environment variables or user secrets.");
}

builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter()));
>>>>>>> b6ce08e1fbb5464bdaeb2e4bc643a7e5a6032922
builder.Services.AddEndpointsApiExplorer();
builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection(JwtOptions.SectionName));
builder.Services.Configure<ConsentOptions>(builder.Configuration.GetSection(ConsentOptions.SectionName));
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtIssuer,
            ValidateAudience = true,
            ValidAudience = jwtAudience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSigningKey)),
            ValidateLifetime = true,
            RequireExpirationTime = true,
            ClockSkew = TimeSpan.FromMinutes(1),
            NameClaimType = "sub",
            RoleClaimType = "role"
        };
    });
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(AuthorizationPolicies.Staff, policy => policy
        .RequireAuthenticatedUser()
        .RequireRole(AuthorizationRoles.Staff));
    options.AddPolicy(AuthorizationPolicies.Patient, policy => policy
        .RequireAuthenticatedUser()
        .RequireRole(AuthorizationRoles.Patient));
});
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter a JWT bearer token."
    });
});

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IPasswordHasher, PasswordHasher>();
builder.Services.AddSingleton<ITokenService, TokenService>();
builder.Services.AddSingleton<IAuditLogger, InMemoryAuditLogger>();
builder.Services.AddSingleton<INotificationSender, LoggingNotificationSender>();
builder.Services.AddSingleton<IOtpService, InMemoryOtpService>();
builder.Services.AddSingleton<IStaffUserStore, InMemoryStaffUserStore>();
builder.Services.AddSingleton<IPatientStore, InMemoryPatientStore>();
builder.Services.AddSingleton<DevelopmentDataSeeder>();

if (builder.Environment.IsDevelopment())
{
    builder.Services.AddSingleton<IFaydaClient, FakeFaydaClient>();
    builder.Services.AddSingleton<IConsentRequestStore, InMemoryConsentRequestStore>();
    builder.Services.AddSingleton<IConsentGrantStore, InMemoryConsentGrantStore>();
    builder.Services.AddSingleton<IPatientIdentityResolver, DevelopmentPatientIdentityResolver>();
    builder.Services.AddSingleton<IConsentChecker, DevelopmentConsentChecker>();
}
else
{
    throw new InvalidOperationException("Production Fayda and durable consent/patient stores are not configured.");
}

// SETUP THE IN-MEMORY DATABASE
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseInMemoryDatabase("FydaHealthDb"));

// Register Services
builder.Services.AddScoped<IFacilityService, FacilityService>();
builder.Services.AddScoped<IStaffService, StaffService>();
builder.Services.AddScoped<IAdminService, AdminService>();

var app = builder.Build();

<<<<<<< HEAD
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    
    // Check if policies exist, if not, add them
    if (!db.SystemPolicies.Any())
    {
        db.SystemPolicies.AddRange(
            new SystemPolicy { PolicyName = "OtpExpiryMinutes", PolicyValue = "5", Description = "How long an OTP is valid" },
            new SystemPolicy { PolicyName = "ConsentDurationMinutes", PolicyValue = "15", Description = "Default consent window duration" }
        );
        db.SaveChanges();
    }
}

// Configure the HTTP request pipeline.
=======
>>>>>>> b6ce08e1fbb5464bdaeb2e4bc643a7e5a6032922
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();

    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<DevelopmentDataSeeder>().SeedAsync();
}

app.UseHttpsRedirection();
<<<<<<< HEAD
=======

app.UseAuthentication();
>>>>>>> b6ce08e1fbb5464bdaeb2e4bc643a7e5a6032922
app.UseAuthorization();
app.MapControllers();

app.Run();