using MarineTransport.Api.Data;
using MarineTransport.Api.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MarineTransport.Api.Controllers;

[ApiController]
[Route("api/users")]
[Authorize(Policy = "DispatcherOnly")]
public class UsersController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public UsersController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet("captains")]
    public async Task<IActionResult> GetCaptains()
    {
        var captains = await _context.Users
            .Where(user =>
                user.Role == UserRole.Captain &&
                user.IsActive)
            .OrderBy(user => user.Login)
            .Select(user => new
            {
                id = user.Id,
                login = user.Login
            })
            .ToListAsync();

        return Ok(captains);
    }
}
