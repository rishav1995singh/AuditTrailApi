using AuditTrail.Api.Filters;
using AuditTrail.Application.Contracts;
using AuditTrail.Application.Diff;
using AuditTrail.Application.Validation;
using AuditTrail.Infrastructure.Persistence;
using AuditTrail.Infrastructure.Repositories;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

// Controllers + global exception filter + JSON enum conversion
builder.Services.AddControllers(options =>
{
    options.Filters.Add<ApiExceptionFilter>();
})
.AddJsonOptions(o =>
{
    // Ensures enums like AuditAction appear as strings in JSON/Swagger
    o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

// Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// EF Core: InMemory provider
builder.Services.AddDbContext<AuditDbContext>(o =>
    o.UseInMemoryDatabase("AuditDb"));

// DI: Application & Infrastructure
builder.Services.AddScoped<IAuditDiffService, AuditDiffService>();
builder.Services.AddScoped<IAuditRepository, AuditRepository>();

// Validation
builder.Services.AddScoped<IValidator<AuditRequest>, AuditRequestValidator>();

var app = builder.Build();

// Swagger in Development (toggle to always-on if you prefer)
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
