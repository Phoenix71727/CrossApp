using Api.Contracts;
using Api.Endpoints;
using Api.Infrastructure;
using Api.Validators;
using Core.Abstractions;
using Core.Domain;
using FluentValidation;
using Infrastructure;
using Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

var rawConnection = builder.Configuration.GetConnectionString("AppDb") ?? "Data Source=data/app.db";
var csb = new SqliteConnectionStringBuilder(rawConnection);
if (!Path.IsPathRooted(csb.DataSource))
{
    var repoRoot = Path.GetFullPath(Path.Combine(builder.Environment.ContentRootPath, "..", ".."));
    var baseDir = File.Exists(Path.Combine(repoRoot, "CrossApp.sln"))
        ? repoRoot
        : builder.Environment.ContentRootPath;

    var fullPath = Path.Combine(baseDir, csb.DataSource);
    Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
    csb.DataSource = fullPath;
}

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails(); // RFC 9457
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddSingleton<IValidator<SaveOrderRequest>, SaveOrderRequestValidator>();
builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlite(csb.ConnectionString));
builder.Services.AddScoped<IOrderStore, EfOrderStore>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    if (app.Environment.IsDevelopment())
    {
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Database.Migrate();

        if (!db.Orders.Any())
        {
            var store = scope.ServiceProvider.GetRequiredService<IOrderStore>();
            foreach (var seedOrder in CreateSeedOrders())
            {
                store.Add(seedOrder);
            }
        }
    }
}

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.MapGet("/health", () => TypedResults.Ok(new { status = "ok" })).WithTags("Health");
app.MapOrders();

app.Run();

static IEnumerable<Order> CreateSeedOrders()
{
    var o1 = Order.Create("ORD-1001", "CUST-KIEV-1", new DateTime(2026, 11, 20, 10, 0, 0, DateTimeKind.Utc));
    o1.AddLine("PROD-01", "Цемент М400 (50 кг)", 245.50m, 10);
    o1.AddLine("PROD-02", "Пісок будівельний фасований", 85.00m, 20);

    var o2 = Order.Create("ORD-1002", "CUST-LVIV-2", new DateTime(2026, 11, 21, 12, 30, 0, DateTimeKind.Utc));
    o2.AddLine("PROD-03", "Цегла керамічна рядова", 12.30m, 200);

    return [o1, o2];
}

public partial class Program;
