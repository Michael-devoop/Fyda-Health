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
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.AddFilter<Microsoft.Extensions.Logging.EventLog.EventLogLoggerProvider>(null, LogLevel.None);

builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter()));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOptions<ConsentOptions>()
    .Bind(builder.Configuration.GetSection(ConsentOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddFydaHealthAuthentication(builder.Configuration);
builder.Services.AddFydaHealthAuthorization();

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
builder.Services.AddHttpContextAccessor();

// Demo mode hosts the app with fake identity checks and fake seed data. Never use it with real patients.
var demo = builder.Configuration.GetValue("Demo:Enabled", false);
if (demo && !builder.Environment.IsDevelopment() && (builder.Configuration["Demo:SeedPassword"]?.Length ?? 0) < 12)
{
    throw new InvalidOperationException("Demo mode needs Demo:SeedPassword of at least 12 characters.");
}

// An SMSEthiopia API key switches one-time codes from the log to SMS.
var smsSection = builder.Configuration.GetSection(SmsEthiopiaOptions.SectionName);
// Demo mode also needs PlaceholderTo, so that made-up seed numbers are never texted.
if (!string.IsNullOrWhiteSpace(smsSection["ApiKey"]) &&
    (!demo || !string.IsNullOrWhiteSpace(smsSection["PlaceholderTo"])))
{
    builder.Services.AddOptions<SmsEthiopiaOptions>()
        .Bind(smsSection)
        .ValidateOnStart();
    builder.Services.AddHttpClient<INotificationSender, SmsEthiopiaNotificationSender>(http => http.Timeout = TimeSpan.FromSeconds(15));
}
else
{
    builder.Services.AddSingleton<INotificationSender, LoggingNotificationSender>();
}

// A configured client id selects the real Fayda client; the fake one is for Development and demo mode.
var faydaSection = builder.Configuration.GetSection(FaydaOptions.SectionName);
if (!string.IsNullOrWhiteSpace(faydaSection["ClientId"]))
{
    builder.Services.AddOptions<FaydaOptions>()
        .Bind(faydaSection)
        .Validate(o => !string.IsNullOrWhiteSpace(o.PrivateKey), "Configure Fayda:PrivateKey.")
        .ValidateOnStart();
    builder.Services.AddHttpClient<IFaydaClient, EsignetFaydaClient>(http => http.Timeout = TimeSpan.FromSeconds(20));
}
else if (builder.Environment.IsDevelopment() || demo)
{
    builder.Services.AddSingleton<IFaydaClient, FakeFaydaClient>();
}
else
{
    throw new InvalidOperationException("Production Fayda client is not configured; set Fayda:ClientId and Fayda:PrivateKey.");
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
builder.Services.AddScoped<IStaffRefreshTokenService, PostgresStaffRefreshTokenService>();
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
builder.Services.AddScoped<IFacilityDirectory, FacilityDirectory>();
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
builder.Services.AddScoped<PharmServices.IAuditApiClient, PharmServices.InProcessAuditApiClient>();

// Prescription module (Dev 4), wired to the single-host in-process peer adapters.
builder.Services.Configure<RxServices.PrescriptionOptions>(
    builder.Configuration.GetSection(RxServices.PrescriptionOptions.Section));
builder.Services.Configure<RxServices.PrescriptionServiceClientsOptions>(
    builder.Configuration.GetSection(RxServices.PrescriptionServiceClientsOptions.Section));
builder.Services.AddDbContext<RxServices.PrescriptionDbContext>(options =>
    options.UseModuleDb(appDbConnectionString, RxServices.PrescriptionDbContext.Schema));
builder.Services.AddScoped<RxServices.ICurrentUser, RxServices.HttpCurrentUser>();
builder.Services.AddScoped<RxServices.IFacilityResolver, RxServices.StaffFacilityResolver>();
builder.Services.AddSingleton<RxServices.IHubPusher, RxServices.LoggingHubPusher>();
builder.Services.AddScoped<RxServices.IConsentApiClient, RxServices.InProcessConsentApiClient>();
builder.Services.AddScoped<RxServices.IVisitApiClient, RxServices.InProcessVisitApiClient>();
builder.Services.AddScoped<RxServices.IAuditApiClient, RxServices.InProcessAuditApiClient>();
builder.Services.AddScoped<RxServices.INotificationApiClient, RxServices.InProcessNotificationApiClient>();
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

// Hosts without a release step (Render's free plan) apply pending migrations here.
if (app.Configuration.GetValue("Database:MigrateOnStartup", false))
{
    await using var migrationScope = app.Services.CreateAsyncScope();
    var services = migrationScope.ServiceProvider;
    DbContext[] contexts =
    [
        services.GetRequiredService<AppDbContext>(),
        services.GetRequiredService<IdentityDbContext>(),
        services.GetRequiredService<AuditDbContext>(),
        services.GetRequiredService<PharmServices.PharmacyDbContext>(),
        services.GetRequiredService<RxServices.PrescriptionDbContext>(),
        services.GetRequiredService<ClinicalDbContext>(),
        services.GetRequiredService<LaboratoryDbContext>(),
        services.GetRequiredService<PortalDbContext>()
    ];
    foreach (var context in contexts)
        await context.Database.MigrateAsync();
}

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
}

if (app.Environment.IsDevelopment() || demo)
{
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<DevelopmentDataSeeder>().SeedAsync();
    var pharmacyDb = scope.ServiceProvider.GetRequiredService<PharmServices.PharmacyDbContext>();
    await PharmServices.PharmacySeeder.SeedAsync(
        pharmacyDb,
        Guid.Parse("00000000-0000-0000-0000-000000000001"));
    var prescriptionDb = scope.ServiceProvider.GetRequiredService<RxServices.PrescriptionDbContext>();

    // Link a demo prescription to a real clinical patient using real Pharmacy catalog
    // drug ids so the pharmacist work list has data in development.
    var identityPatients = scope.ServiceProvider.GetRequiredService<IPatientStore>();
    var staffUsers = scope.ServiceProvider.GetRequiredService<IStaffUserStore>();
    var demoPatient = await identityPatients.FindByFaydaIdAsync("3078213602903794");
    var demoDoctor = (await staffUsers.ListAsync()).FirstOrDefault(user =>
        user.IsActive &&
        user.Memberships.Any(membership =>
            membership.FacilityId == DevelopmentDataSeeder.FacilityId &&
            membership.Status == FaydHealth.Api.Modules.IdentityConsent.Models.StaffMembershipStatuses.Active &&
            AuthorizationRoles.NormalizeStaffRoles(membership.Roles).Contains(AuthorizationRoles.Doctor)));
    var warfarin = await pharmacyDb.Drugs.FirstOrDefaultAsync(drug => drug.Name == "Warfarin");
    var paracetamol = await pharmacyDb.Drugs.FirstOrDefaultAsync(drug => drug.Name == "Paracetamol");
    if (demoPatient is not null && demoDoctor is not null && warfarin is not null && paracetamol is not null)
    {
        await RxServices.PrescriptionSeeder.SeedDemoAsync(
            prescriptionDb,
            demoPatient.Id,
            demoPatient.FullName,
            demoDoctor.Id,
            demoDoctor.FullName,
            DevelopmentDataSeeder.FacilityId,
            [
                new RxServices.PrescriptionSeeder.DemoItem(
                    warfarin.Id, warfarin.Name, warfarin.Strength, warfarin.Form, warfarin.AtcCode,
                    "1 tablet", "once daily at night", 7, 7, warfarin.RefillLimit,
                    "Take at the same time each evening; monitor INR."),
                new RxServices.PrescriptionSeeder.DemoItem(
                    paracetamol.Id, paracetamol.Name, paracetamol.Strength, paracetamol.Form, paracetamol.AtcCode,
                    "1 tablet", "every 8 hours as needed", 5, 15, paracetamol.RefillLimit,
                    "Take after food.")
            ]);
    }
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", () => Results.Json(new { status = "ok" }));

app.MapControllers();

app.Run();

public partial class Program;
