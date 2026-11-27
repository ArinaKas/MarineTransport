using Microsoft.EntityFrameworkCore;
using MarineTransport.ReferenceData.Data;

var builder = WebApplication.CreateBuilder(args);

// Регистрация контроллеров
builder.Services.AddControllers();

// Регистрация контекста базы данных
builder.Services.AddDbContext<ReferenceDataContext>(options =>
    options.UseSqlite(
        builder.Configuration.GetConnectionString("ReferenceData")
    )
);

// Настройка OpenAPI
builder.Services.AddOpenApi();

var app = builder.Build();

// Настройка HTTP-конвейера
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();