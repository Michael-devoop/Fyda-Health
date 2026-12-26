using System.Text;
using FydaHealth.Api.Common;
using FydaHealth.Api.Data;
using FydaHealth.Api.Modules.Administration.Models;
using FydaHealth.Api.Modules.Administration.Services;
using FydaHealth.Api.Modules.ClinicalRecords.Services;
using FydaHealth.Api.Modules.Laboratory.Services;
using FydaHealth.Api.Modules.Facilities.Services;
using FydaHealth.Api.Modules.Staff.Services;
using PharmServices = FaydaHealth.Pharmacy.Services;
using RxServices = FaydaHealth.Prescriptions.Services;
using FaydHealth.Api.Configuration;
using FaydHealth.Api.Modules.IdentityConsent.Integrations.Fayda;
using FaydHealth.Api.Modules.IdentityConsent.Services;
using FaydHealth.Api.Shared.Auditing;
using FaydHealth.Api.Shared.Authorization;
using FaydHealth.Api.Shared.Authorization.Consent;
using FaydHealth.Api.Shared.Notifications;
using FydaHealth.Api.Modules.Audit.Services;
using FydaHealth.Api.Modules.Notifications.Services;
using FydaHealth.Api.Modules.PatientPortal.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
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

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOptions<JwtOptions>()
    .Bind(builder.Configuration.GetSection(JwtOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddOptions<ConsentOptions>()
    .Bind(builder.Configuration.GetSection(ConsentOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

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

    // Pharmacy module permission policies (registered here because the module's
    // route attributes reference them by name).
    options.AddPolicy(PharmServices.PharmacyPermissions.DrugsRead, policy => policy
        .RequireAuthenticatedUser()
        .RequireRole(AuthorizationRoles.Doctor, AuthorizationRoles.Pharmacist, AuthorizationRoles.Admin));
    options.AddPolicy(PharmServices.PharmacyPermissions.DrugsManage, policy => policy
        .RequireAuthenticatedUser()
        .RequireRole(AuthorizationRoles.Admin));
    options.AddPolicy(PharmServices.PharmacyPermissions.DrugsStock, policy => policy
        .RequireAuthenticatedUser()
        .RequireRole(AuthorizationRoles.Pharmacist, AuthorizationRoles.Admin));

    // Prescription module permission policies (route attributes reference them by name).
    options.AddPolicy(RxServices.PrescriptionPermissions.PrescriptionsWrite, policy => policy
        .RequireAuthenticatedUser()
        .RequireRole(AuthorizationRoles.Doctor));
    options.AddPolicy(RxServices.PrescriptionPermissions.PrescriptionsRead, policy => policy
        .RequireAuthenticatedUser()
        .RequireRole(AuthorizationRoles.Doctor, AuthorizationRoles.Pharmacist));
    options.AddPolicy(RxServices.PrescriptionPermissions.PrescriptionsCancel, policy => policy
        .RequireAuthenticatedUser()
        .RequireRole(AuthorizationRoles.Doctor));
    options.AddPolicy(RxServices.PrescriptionPermissions.WorklistRead, policy => policy
        .RequireAuthenticatedUser()
        .RequireRole(AuthorizationRoles.Pharmacist));
    options.AddPolicy(RxServices.PrescriptionPermissions.DispenseCreate, policy => policy
        .RequireAuthenticatedUser()
        .RequireRole(AuthorizationRoles.Pharmacist));
    options.AddPolicy(RxServices.PrescriptionPermissions.DispenseRead, policy => policy
        .RequireAuthenticatedUser()
        .RequireRole(AuthorizationRoles.Pharmacist, AuthorizationRoles.Doctor));
    options.AddPolicy(RxServices.PrescriptionPermissions.ScheduleWrite, policy => policy
        .RequireAuthenticatedUser()
        .RequireRole(AuthorizationRoles.Pharmacist, AuthorizationRoles.Doctor));
});

builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "FydaHealth API", Version = "v1" });
    var xml = Path.Combine(AppContext.BaseDirectory, "FydaHealth.Api.xml");
    if (File.Exists(xml)) options.IncludeXmlComments(xml);
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter a JWT bearer token."
    });
    options.AddSecurityRequirement(doc =>
    {
        var req = new OpenApiSecurityRequirement();
        req[new OpenApiSecuritySchemeReference("Bearer", doc)] = [];
        return req;
    });
});

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IPasswordHasher, PasswordHasher>();
builder.Services.AddSingleton<ITokenService, TokenService>();
builder.Services.AddSingleton<INotificationSender, LoggingNotificationSender>();
builder.Services.AddHttpContextAccessor();

if (builder.Environment.IsDevelopment())
{
    builder.Services.AddSingleton<IFaydaClient, FakeFaydaClient>();
}
else
{
    throw new InvalidOperationException("Production Fayda client is not configured; the identity stores use PostgreSQL.");
}

var appDbConnectionString = builder.Configuration.GetConnectionString("FydaHealth");
if (string.IsNullOrWhiteSpace(appDbConnectionString))
{
    throw new InvalidOperationException("Configure ConnectionStrings:FydaHealth using user secrets or the ConnectionStrings__FydaHealth environment variable.");
}

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseAppDb(appDbConnectionString));

// Identity, consent and OTP module (PostgreSQL schema `identity`)
builder.Services.AddDbContext<IdentityDbContext>(options =>
    options.UseModuleDb(appDbConnectionString, IdentityDbContext.Schema));
builder.Services.AddScoped<IStaffUserStore, PostgresStaffUserStore>();
builder.Services.AddScoped<IPatientStore, PostgresPatientStore>();
builder.Services.AddScoped<IConsentRequestStore, PostgresConsentRequestStore>();
builder.Services.AddScoped<IConsentGrantStore, PostgresConsentGrantStore>();
builder.Services.AddScoped<IPatientIdentityResolver, PostgresPatientIdentityResolver>();
builder.Services.AddScoped<IConsentChecker, ConsentGrantChecker>();
builder.Services.AddScoped<IOtpService, PostgresOtpService>();
builder.Services.AddScoped<DevelopmentDataSeeder>();

// Audit events (PostgreSQL schema `audit`); singleton consumers create a short-lived
// DbContext per operation through the factory.
builder.Services.AddDbContextFactory<AuditDbContext>(options =>
    options.UseModuleDb(appDbConnectionString, AuditDbContext.Schema));
builder.Services.AddSingleton<AuditEventStore>();
builder.Services.AddSingleton<IAuditLogger>(sp => sp.GetRequiredService<AuditEventStore>());
builder.Services.AddSingleton<IAuditLogReader>(sp => sp.GetRequiredService<AuditEventStore>());

builder.Services.AddScoped<IFacilityService, FacilityService>();
builder.Services.AddScoped<IStaffService, StaffService>();
builder.Services.AddScoped<IAdminService, AdminService>();

// Clinical core (PostgreSQL schema `clinical`) + laboratory orders/results
// (PostgreSQL schema `laboratory`).
builder.Services.AddDbContextFactory<ClinicalDbContext>(options =>
    options.UseModuleDb(appDbConnectionString, ClinicalDbContext.Schema));
builder.Services.AddDbContextFactory<LaboratoryDbContext>(options =>
    options.UseModuleDb(appDbConnectionString, LaboratoryDbContext.Schema));
builder.Services.AddScoped<IClinicalRecordsService>(sp => new ClinicalRecordsService(
    sp.GetRequiredService<IDbContextFactory<ClinicalDbContext>>(),
    sp.GetRequiredService<IDbContextFactory<LaboratoryDbContext>>(),
    sp.GetRequiredService<IPatientStore>(),
    sp.GetRequiredService<IConsentChecker>(),
    sp.GetRequiredService<RxServices.IMedicationReadService>(),
    sp.GetRequiredService<TimeProvider>())
{
    FailClosed = builder.Configuration.GetValue("Authorization:FailClosed", true)
});
builder.Services.AddSingleton<IAuditService, AuditService>();

// Notifications and patient portal state (PostgreSQL schema `portal`).
builder.Services.AddDbContextFactory<PortalDbContext>(options =>
    options.UseModuleDb(appDbConnectionString, PortalDbContext.Schema));
builder.Services.AddSingleton<INotificationService, NotificationService>();
builder.Services.AddScoped<IPatientPortalService, PatientPortalService>();

// Pharmacy module (Dev 4)
builder.Services.Configure<PharmServices.PharmacyOptions>(
    builder.Configuration.GetSection(PharmServices.PharmacyOptions.Section));
builder.Services.Configure<PharmServices.PharmacyServiceClientsOptions>(
    builder.Configuration.GetSection(PharmServices.PharmacyServiceClientsOptions.Section));
builder.Services.AddDbContext<PharmServices.PharmacyDbContext>(options =>
    options.UseModuleDb(appDbConnectionString, PharmServices.PharmacyDbContext.Schema));
builder.Services.AddScoped<PharmServices.IDrugCatalogService, PharmServices.DrugCatalogService>();
builder.Services.AddScoped<PharmServices.ICurrentUser, PharmServices.HttpCurrentUser>();
builder.Services.AddSingleton<PharmServices.IHubPusher, PharmServices.LoggingHubPusher>();
builder.Services.AddHttpClient();
builder.Services.AddScoped<PharmServices.IAuditApiClient, PharmServices.AuditApiClient>();

// Prescription module (Dev 4)
builder.Services.Configure<RxServices.PrescriptionOptions>(
    builder.Configuration.GetSection(RxServices.PrescriptionOptions.Section));
builder.Services.Configure<RxServices.PrescriptionServiceClientsOptions>(
    builder.Configuration.GetSection(RxServices.PrescriptionServiceClientsOptions.Section));
builder.Services.Configure<RxServices.PeerStubsOptions>(
    builder.Configuration.GetSection(RxServices.PeerStubsOptions.Section));
builder.Services.AddDbContext<RxServices.PrescriptionDbContext>(options =>
    options.UseModuleDb(appDbConnectionString, RxServices.PrescriptionDbContext.Schema));
builder.Services.AddScoped<RxServices.ICurrentUser, RxServices.HttpCurrentUser>();
builder.Services.AddScoped<RxServices.IFacilityResolver, RxServices.StaffFacilityResolver>();
builder.Services.AddSingleton<RxServices.IHubPusher, RxServices.LoggingHubPusher>();
builder.Services.AddScoped<RxServices.IConsentApiClient, RxServices.StubConsentApi>();
builder.Services.AddScoped<RxServices.IVisitApiClient, RxServices.StubVisitApi>();
builder.Services.AddScoped<RxServices.IAuditApiClient, RxServices.StubAuditApi>();
builder.Services.AddScoped<RxServices.INotificationApiClient, RxServices.StubNotificationApi>();
builder.Services.AddScoped<RxServices.IDrugApiClient, RxServices.InProcessDrugApiClient>();
builder.Services.AddScoped<RxServices.IDrugInteractionChecker, RxServices.DrugInteractionChecker>();
builder.Services.AddScoped<RxServices.IPrescriptionService, RxServices.PrescriptionService>();
builder.Services.AddScoped<RxServices.IMedicationReadService, RxServices.MedicationReadService>();
builder.Services.AddScoped<RxServices.IDispensingService, RxServices.DispensingService>();
builder.Services.AddScoped<RxServices.IMedicationScheduleService, RxServices.MedicationScheduleService>();
builder.Services.AddHostedService<RxServices.PrescriptionExpiryService>();
builder.Services.AddHostedService<RxServices.AuditOutboxFlusher>();

var app = builder.Build();

app.UseMiddleware<ExceptionHandlingMiddleware>();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var defaultPolicies = new[]
    {
        new SystemPolicy { PolicyName = "OtpExpiryMinutes", PolicyValue = "5", Description = "How long an OTP is valid" },
        new SystemPolicy { PolicyName = "ConsentDurationMinutes", PolicyValue = "15", Description = "Default consent window duration" }
    };
    foreach (var policy in defaultPolicies)
    {
        if (!db.SystemPolicies.Any(existing => existing.PolicyName == policy.PolicyName))
            db.SystemPolicies.Add(policy);
    }
    db.SaveChanges();
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();

    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<DevelopmentDataSeeder>().SeedAsync();
    await PharmServices.PharmacySeeder.SeedAsync(
        scope.ServiceProvider.GetRequiredService<PharmServices.PharmacyDbContext>(),
        Guid.Parse("00000000-0000-0000-0000-000000000001"));
    await RxServices.PrescriptionSeeder.SeedAsync(
        scope.ServiceProvider.GetRequiredService<RxServices.PrescriptionDbContext>(),
        stubDrugsEnabled: false);
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", () => Results.Json(new { status = "ok" }));

app.MapControllers();

app.Run();
