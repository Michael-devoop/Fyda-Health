using FydaHealth.Api.Common;
using FydaHealth.Api.Services;
using FydaHealth.Api.Services.ClinicalRecordsService;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter()));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new Microsoft.OpenApi.OpenApiInfo { Title = "FydaHealth API", Version = "v1" });
    var xml = Path.Combine(AppContext.BaseDirectory, "FydaHealth.Api.xml");
    if (File.Exists(xml)) options.IncludeXmlComments(xml);
    options.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = Microsoft.OpenApi.SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = Microsoft.OpenApi.ParameterLocation.Header,
        Description = "Staff JWT once Dev 1/Dev 2 auth is merged. Dev headers X-Actor-Id, X-Role, X-Facility-Id, X-Consent and X-Otp-Verified are also honoured (see Docs/API_ENDPOINTS.md)."
    });
});

// Shared in-memory store for this branch (same pattern as the existing clinical module).
// Dev 1/2/5 modules replace the actor/consent/audit seams when merged.
builder.Services.AddSingleton<InMemoryStore>();
builder.Services.AddSingleton<IClinicalRecordsService>(sp => new ClinicalRecordsService(sp.GetRequiredService<InMemoryStore>())
{
    FailClosed = builder.Configuration.GetValue("Authorization:FailClosed", false)
});
builder.Services.AddHttpContextAccessor();

var app = builder.Build();

app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthorization();

app.MapGet("/health", () => Results.Json(new { status = "ok" }));

app.MapControllers();

app.Run();
