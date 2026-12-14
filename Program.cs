using FydaHealth.Api.Data;
using Microsoft.EntityFrameworkCore;
using FydaHealth.Api.Modules.Facilities.Services;
using FydaHealth.Api.Modules.Staff.Services;
using FydaHealth.Api.Modules.Administration.Services;
using FydaHealth.Api.Modules.Administration.Models;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// SETUP THE IN-MEMORY DATABASE
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseInMemoryDatabase("FydaHealthDb"));

// Register Services
builder.Services.AddScoped<IFacilityService, FacilityService>();
builder.Services.AddScoped<IStaffService, StaffService>();
builder.Services.AddScoped<IAdminService, AdminService>();

var app = builder.Build();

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
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();