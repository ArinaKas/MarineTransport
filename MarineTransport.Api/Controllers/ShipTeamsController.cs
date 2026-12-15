using MarineTransport.Api.Data;
using MarineTransport.Api.Enums;
using MarineTransport.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MarineTransport.Api.Controllers;

[ApiController]
[Route("api/ship-teams")]
[Authorize(Policy = "DispatcherOnly")]
public class ShipTeamsController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public ShipTeamsController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var teams = await _context.ShipTeams
            .AsNoTracking()
            .Include(t => t.Ship)
            .Include(t => t.CrewMembers)
            .OrderByDescending(t => t.AssignmentDate)
            .Select(t => new
            {
                t.Id,
                t.ShipId,
                ShipName = t.Ship.Name,
                t.AssignmentDate,
                t.EndDate,
                CrewMembers = t.CrewMembers.Select(c => new
                {
                    c.Id,
                    c.LastName,
                    c.FirstName,
                    c.Position,
                    Status = c.Status.ToString()
                })
            })
            .ToListAsync();

        return Ok(teams);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var team = await _context.ShipTeams
            .AsNoTracking()
            .Include(t => t.Ship)
            .Include(t => t.CrewMembers)
            .Where(t => t.Id == id)
            .Select(t => new
            {
                t.Id,
                t.ShipId,
                ShipName = t.Ship.Name,
                t.AssignmentDate,
                t.EndDate,
                CrewMembers = t.CrewMembers.Select(c => new
                {
                    c.Id,
                    c.LastName,
                    c.FirstName,
                    c.Position,
                    Status = c.Status.ToString()
                })
            })
            .FirstOrDefaultAsync();

        if (team == null)
            return NotFound(new { message = "Команда не найдена." });

        return Ok(team);
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateShipTeamDto dto)
    {
        if (dto.ShipId <= 0)
            return BadRequest(new { message = "Укажите корректный идентификатор судна." });

        var shipExists = await _context.Ships
            .AnyAsync(s => s.Id == dto.ShipId);

        if (!shipExists)
            return BadRequest(new { message = "Указанное судно не найдено." });

        var activeTeamExists = await _context.ShipTeams
            .AnyAsync(t => t.ShipId == dto.ShipId && t.EndDate == null);

        if (activeTeamExists)
            return Conflict(new { message = "У этого судна уже есть действующая команда." });

        var memberIds = dto.CrewMemberIds.Distinct().ToList();

        if (memberIds.Count == 0)
            return BadRequest(new { message = "Добавьте хотя бы одного члена экипажа." });

        if (memberIds.Any(id => id <= 0))
            return BadRequest(new { message = "Идентификаторы членов экипажа должны быть положительными." });

        var members = await _context.CrewMembers
            .Where(m => memberIds.Contains(m.Id))
            .ToListAsync();

        if (members.Count != memberIds.Count)
            return BadRequest(new { message = "Один или несколько членов экипажа не найдены." });

        if (members.Any(m => m.Status != CrewMemberStatus.Available))
            return BadRequest(new
            {
                message = "Назначать можно только свободных членов экипажа."
            });

        var team = new ShipTeam
        {
            ShipId = dto.ShipId,
            AssignmentDate = DateTime.UtcNow,
            CrewMembers = members
        };

        foreach (var member in members)
            member.Status = CrewMemberStatus.Assigned;

        await _context.ShipTeams.AddAsync(team);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = team.Id },
            new { message = "Команда успешно сформирована.", team.Id });
    }

    [HttpPost("{id:int}/members/{memberId:int}")]
    public async Task<IActionResult> AddMember(int id, int memberId)
    {
        var team = await _context.ShipTeams
            .Include(t => t.CrewMembers)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (team == null)
            return NotFound(new { message = "Команда не найдена." });

        if (team.EndDate != null)
            return BadRequest(new { message = "Нельзя изменять завершённую команду." });

        var member = await _context.CrewMembers.FindAsync(memberId);

        if (member == null)
            return NotFound(new { message = "Член экипажа не найден." });

        if (member.Status != CrewMemberStatus.Available)
            return BadRequest(new
            {
                message = "Добавлять можно только свободных членов экипажа."
            });

        team.CrewMembers.Add(member);
        member.Status = CrewMemberStatus.Assigned;

        await _context.SaveChangesAsync();

        return Ok(new { message = "Член экипажа добавлен в команду." });
    }

    [HttpDelete("{id:int}/members/{memberId:int}")]
    public async Task<IActionResult> RemoveMember(int id, int memberId)
    {
        var team = await _context.ShipTeams
            .Include(t => t.CrewMembers)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (team == null)
            return NotFound(new { message = "Команда не найдена." });

        if (team.EndDate != null)
            return BadRequest(new { message = "Нельзя изменять завершённую команду." });

        var member = team.CrewMembers.FirstOrDefault(c => c.Id == memberId);

        if (member == null)
            return NotFound(new { message = "Этот член экипажа не входит в команду." });

        team.CrewMembers.Remove(member);
        member.Status = CrewMemberStatus.Available;

        await _context.SaveChangesAsync();

        return Ok(new { message = "Член экипажа исключён из команды." });
    }

    [HttpPost("{id:int}/close")]
    public async Task<IActionResult> CloseTeam(int id)
    {
        var team = await _context.ShipTeams
            .Include(t => t.CrewMembers)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (team == null)
            return NotFound(new { message = "Команда не найдена." });

        if (team.EndDate != null)
            return BadRequest(new { message = "Команда уже завершена." });

        team.EndDate = DateTime.UtcNow;

        foreach (var member in team.CrewMembers)
            member.Status = CrewMemberStatus.Available;

        await _context.SaveChangesAsync();

        return Ok(new { message = "Команда завершена. Члены экипажа освобождены." });
    }
}

public class CreateShipTeamDto
{
    public int ShipId { get; set; }
    public List<int> CrewMemberIds { get; set; } = new();
}
