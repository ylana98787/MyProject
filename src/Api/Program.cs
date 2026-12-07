using Infrastructure;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Api.Endpoints;
using Core.Abstractions;
using Core.Storage;
using Scalar.AspNetCore;
using Api.Contracts;
using FluentValidation;

var builder = WebApplication.CreateBuilder(args);

// 1. Додаємо OpenAPI та ProblemDetails (для гарних помилок)
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails(); 
builder.Services.AddScoped<IValidator<SaveBookRequest>, SaveBookRequestValidator>();
builder.Services.AddExceptionHandler<Api.Errors.DomainExceptionHandler>();

// Налаштування бази даних SQLite
var rawConnectionString = builder.Configuration.GetConnectionString("AppDb") ?? "Data Source=data/app.db";
var csb = new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder(rawConnectionString);

if (!Path.IsPathRooted(csb.DataSource))
{
    var fullPath = Path.Combine(builder.Environment.ContentRootPath, csb.DataSource);
    Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
    csb.DataSource = fullPath;
}

builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlite(csb.ConnectionString));

if (builder.Environment.IsEnvironment("Testing"))
{
    builder.Services.AddSingleton<IBookStore, InMemoryBookStore>();
}
else
{
    builder.Services.AddScoped<IBookStore, EfBookStore>();
}
// Додаємо CORS для доступу з Blazor Web
var webOrigin = builder.Configuration["Cors:WebOrigin"] ?? "http://localhost:5090";
builder.Services.AddCors(options =>
{
    options.AddPolicy("web", policy =>
    {
        policy.WithOrigins(webOrigin)
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});
var app = builder.Build();
app.UseCors("web");

// 3. Обробка помилок (щоб клієнт не бачив Stack Trace)
app.UseExceptionHandler();
app.UseStatusCodePages();

// 4. OpenAPI та Scalar лише для Development
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

// 5. Хелсчек (перевірка, що сервер живий)
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

// 6. Підключаємо наші маршрути для книг
app.MapBooks();

app.Run();public partial class Program { }
