using FydaHealth.Api.Data;
using Microsoft.EntityFrameworkCore;
using FydaHealth.Api.Modules.Facilities.Services;
using FydaHealth.Api.Modules.Staff.Services;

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

var app = builder.Build();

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