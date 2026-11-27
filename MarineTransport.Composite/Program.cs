
using MarineTransport.Composite.Controllers;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

// HTTP-клиент для ReferenceData
builder.Services.AddHttpClient("ReferenceData", client =>
{
    client.BaseAddress = new Uri(
        builder.Configuration["Services:ReferenceData"]!);
});

// HTTP-клиент для Voyages
builder.Services.AddHttpClient("Voyages", client =>
{
    client.BaseAddress = new Uri(
        builder.Configuration["Services:Voyages"]!);
});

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
