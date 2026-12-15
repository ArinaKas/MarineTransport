using MarineTransport.Api.Data;
using MarineTransport.Api.Enums;
using MarineTransport.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MarineTransport.Api.Services;

public class DbInitializer
{
    private readonly ApplicationDbContext _context;
    private readonly IPasswordHasher<User> _passwordHasher;
    private readonly IConfiguration _configuration;

    public DbInitializer(
        ApplicationDbContext context,
        IPasswordHasher<User> passwordHasher,
        IConfiguration configuration)
    {
        _context = context;
        _passwordHasher = passwordHasher;
        _configuration = configuration;
    }

    public async Task InitializeAsync()
    {
        await CreateUserIfNotExistsAsync(
            "InitialUsers:Dispatcher:Login",
            "InitialUsers:Dispatcher:Password",
            UserRole.Dispatcher
        );

        await CreateUserIfNotExistsAsync(
            "InitialUsers:Captain:Login",
            "InitialUsers:Captain:Password",
            UserRole.Captain
        );

        await _context.SaveChangesAsync();
    }

    private async Task CreateUserIfNotExistsAsync(
        string loginKey,
        string passwordKey,
        UserRole role)
    {
        var login = _configuration[loginKey];
        var password = _configuration[passwordKey];

        if (string.IsNullOrWhiteSpace(login) ||
            string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException(
                $"Не заданы настройки первоначального пользователя: {role}."
            );
        }

        var exists = await _context.Users
            .AnyAsync(u => u.Login == login);

        if (exists)
        {
            return;
        }

        var user = new User
        {
            Login = login,
            Role = role,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        user.PasswordHash = _passwordHasher.HashPassword(
            user,
            password
        );

        await _context.Users.AddAsync(user);
    }
}
