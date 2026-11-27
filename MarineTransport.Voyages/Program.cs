using Microsoft.EntityFrameworkCore;
using MarineTransport.Voyages.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

builder.Services.AddDbContext<VoyagesContext>(options =>
    options.UseSqlite(
        builder.Configuration.GetConnectionString("Voyages")
    )
);

builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();