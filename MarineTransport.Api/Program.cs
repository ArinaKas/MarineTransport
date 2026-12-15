using MarineTransport.Api.Data;
using MarineTransport.Api.Models;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MarineTransport.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// Подключение основной базы данных.
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(
        builder.Configuration.GetConnectionString("DefaultConnection")
    )
);

// Настройка проверки паролей.
builder.Services.AddScoped<
    IPasswordHasher<User>,
    PasswordHasher<User>
>();

// Настройка cookie-аутентификации.
builder.Services
    .AddAuthentication(
        CookieAuthenticationDefaults.AuthenticationScheme
    )
    .AddCookie(options =>
    {
        options.Cookie.Name = "MarineTransport.Auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;

        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;

        // API должен возвращать HTTP-коды,
        // а не перенаправлять пользователя на страницу входа.
        options.Events.OnRedirectToLogin = context =>
        {
            context.Response.StatusCode = 401;
            return Task.CompletedTask;
        };

        options.Events.OnRedirectToAccessDenied = context =>
        {
            context.Response.StatusCode = 403;
            return Task.CompletedTask;
        };
    });

// Авторизация и проверка ролей.
builder.Services.AddAuthorization(options =>
{
    // По умолчанию доступ ко всем API-методам
    // разрешён только авторизованным пользователям.
    options.FallbackPolicy = new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();

    // Политика доступа только для диспетчера.
    options.AddPolicy("DispatcherOnly", policy =>
        policy.RequireRole("Dispatcher"));

    // Политика доступа только для капитана.
    options.AddPolicy("CaptainOnly", policy =>
        policy.RequireRole("Captain"));
});

builder.Services.AddControllers();

builder.Services.AddScoped<DbInitializer>();

// Настройка Swagger.
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Создание первоначальных пользователей.
using (var scope = app.Services.CreateScope())
{
    var initializer = scope.ServiceProvider
        .GetRequiredService<DbInitializer>();

    await initializer.InitializeAsync();
}

// Swagger доступен в режиме разработки.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseDefaultFiles();
app.UseStaticFiles();

// Сначала устанавливаем личность пользователя.
app.UseAuthentication();

// Затем проверяем его права.
app.UseAuthorization();

app.MapControllers();

app.Run();
