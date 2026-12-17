using MarineTransport.Api.Data;
using MarineTransport.Api.DTOs;
using MarineTransport.Api.Enums;
using MarineTransport.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MarineTransport.Api.Controllers;

[ApiController]
[Route("api/users")]
[Authorize(Policy = "DispatcherOnly")]
public class UsersController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly IPasswordHasher<User> _passwordHasher;

    public UsersController(
        ApplicationDbContext context,
        IPasswordHasher<User> passwordHasher)
    {
        _context = context;
        _passwordHasher = passwordHasher;
    }

    // Получение всех аккаунтов капитанов.
    [HttpGet("captains")]
    public async Task<IActionResult> GetCaptains()
    {
        var users = await _context.Users
            .AsNoTracking()
            .Where(u => u.Role == UserRole.Captain)
            .Select(u => new
            {
                u.Id,
                u.Login,
                u.IsActive,
                u.CrewMemberId,
                LastName = u.CrewMember != null
                    ? u.CrewMember.LastName : null,
                FirstName = u.CrewMember != null
                    ? u.CrewMember.FirstName : null,
                MiddleName = u.CrewMember != null
                    ? u.CrewMember.MiddleName : null
            })
            .OrderBy(u => u.Login)
            .ToListAsync();

        return Ok(users.Select(u => new
        {
            u.Id,
            u.Login,
            u.IsActive,
            u.CrewMemberId,
            FullName = u.CrewMemberId == null
                ? "Не привязан к сотруднику"
                : string.Join(" ", new[]
                {
                    u.LastName,
                    u.FirstName,
                    u.MiddleName
                }.Where(s => !string.IsNullOrWhiteSpace(s)))
        }));
    }

    [HttpGet("available-captains")]
    public async Task<IActionResult> GetAvailableCaptains()
    {
        // Сначала получаем членов экипажа,
        // у которых ещё нет привязанной учётной записи.
        var members = await _context.CrewMembers
            .Where(member =>
                !_context.Users.Any(user =>
                    user.CrewMemberId == member.Id))
            .ToListAsync();

        // Проверяем должность в памяти, чтобы корректно
        // обрабатывать русские заглавные и строчные буквы.
        var captains = members
            .Where(member =>
                member.Position.Contains(
                    "капитан",
                    StringComparison.OrdinalIgnoreCase))
            .Select(member => new
            {
                id = member.Id,
                lastName = member.LastName,
                firstName = member.FirstName,
                middleName = member.MiddleName,
                position = member.Position
            })
            .ToList();

        return Ok(captains);
    }

    // Создание аккаунта капитана.
    [HttpPost("captains")]
    public async Task<IActionResult> CreateCaptain(
        CreateCaptainAccountDto dto)
    {
        if (dto.CrewMemberId <= 0 ||
            string.IsNullOrWhiteSpace(dto.Login) ||
            string.IsNullOrWhiteSpace(dto.Password))
        {
            return BadRequest(new
            {
                message = "Выберите сотрудника и заполните логин и пароль."
            });
        }

        var login = dto.Login.Trim();

        if (login.Length < 3 || login.Length > 50)
        {
            return BadRequest(new
            {
                message = "Логин должен содержать от 3 до 50 символов."
            });
        }

        if (dto.Password.Length < 8)
        {
            return BadRequest(new
            {
                message = "Пароль должен содержать не менее 8 символов."
            });
        }

        if (await _context.Users.AnyAsync(
            u => u.Login.ToLower() == login.ToLower()))
        {
            return Conflict(new
            {
                message = "Пользователь с таким логином уже существует."
            });
        }

        var member = await _context.CrewMembers
            .FirstOrDefaultAsync(m => m.Id == dto.CrewMemberId);

        if (member == null)
        {
            return NotFound(new
            {
                message = "Член экипажа не найден."
            });
        }

        if (!member.Position.Contains(
            "капитан", StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new
            {
                message = "Создать аккаунт можно только сотруднику с должностью капитана."
            });
        }

        if (await _context.Users.AnyAsync(
            u => u.CrewMemberId == member.Id))
        {
            return Conflict(new
            {
                message = "У этого сотрудника уже есть учётная запись."
            });
        }

        var user = new User
        {
            Login = login,
            Role = UserRole.Captain,
            IsActive = true,
            CrewMemberId = member.Id,
            CreatedAt = DateTime.UtcNow
        };

        user.PasswordHash = _passwordHasher.HashPassword(
            user,
            dto.Password
        );

        await _context.Users.AddAsync(user);
        await _context.SaveChangesAsync();

        return Ok(new
        {
            message = "Аккаунт капитана успешно создан.",
            user.Id,
            user.Login,
            user.CrewMemberId
        });
    }

    // Активация или отключение аккаунта.
    [HttpPut("captains/{id:int}/active")]
    public async Task<IActionResult> SetCaptainActive(
        int id,
        [FromBody] bool isActive)
    {
        var user = await _context.Users
            .FirstOrDefaultAsync(u =>
                u.Id == id && u.Role == UserRole.Captain);

        if (user == null)
        {
            return NotFound(new
            {
                message = "Аккаунт капитана не найден."
            });
        }

        user.IsActive = isActive;

        await _context.SaveChangesAsync();

        return Ok(new
        {
            message = isActive
                ? "Аккаунт капитана активирован."
                : "Аккаунт капитана отключён.",
            user.Id,
            user.IsActive
        });
    }
}
