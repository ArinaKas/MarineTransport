using MarineTransport.Api.Data;
using MarineTransport.Api.Enums;
using MarineTransport.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MarineTransport.Api.Controllers;

[ApiController]
[Route("api/crew-members")]
[Authorize(Policy = "DispatcherOnly")]
public class CrewMembersController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public CrewMembersController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var members = await _context.CrewMembers
            .AsNoTracking()
            .OrderBy(m => m.LastName)
            .ThenBy(m => m.FirstName)
            .Select(m => new
            {
                m.Id,
                m.LastName,
                m.FirstName,
                m.MiddleName,
                m.Position,
                m.DocumentNumber,
                Status = m.Status.ToString()
            })
            .ToListAsync();

        return Ok(members);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var member = await _context.CrewMembers
            .AsNoTracking()
            .Where(m => m.Id == id)
            .Select(m => new
            {
                m.Id,
                m.LastName,
                m.FirstName,
                m.MiddleName,
                m.Position,
                m.DocumentNumber,
                Status = m.Status.ToString()
            })
            .FirstOrDefaultAsync();

        if (member == null)
            return NotFound(new { message = "Член экипажа не найден." });

        return Ok(member);
    }

    [HttpPost]
    public async Task<IActionResult> Create(CrewMember member)
    {
        if (string.IsNullOrWhiteSpace(member.LastName) ||
            string.IsNullOrWhiteSpace(member.FirstName) ||
            string.IsNullOrWhiteSpace(member.Position) ||
            string.IsNullOrWhiteSpace(member.DocumentNumber))
        {
            return BadRequest(new
            {
                message = "Заполните фамилию, имя, должность и номер документа."
            });
        }

        if (!Enum.IsDefined(member.Status))
            return BadRequest(new { message = "Указан неизвестный статус." });

        var documentExists = await _context.CrewMembers
            .AnyAsync(m => m.DocumentNumber == member.DocumentNumber);

        if (documentExists)
            return Conflict(new { message = "Член экипажа с таким номером документа уже существует." });
        
        member.LastName = member.LastName.Trim();
        member.FirstName = member.FirstName.Trim();
        member.MiddleName = member.MiddleName?.Trim() ?? string.Empty;
        member.Position = member.Position.Trim();
        member.DocumentNumber = member.DocumentNumber.Trim();

        member.Id = 0;

        await _context.CrewMembers.AddAsync(member);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = member.Id }, new
        {
            member.Id,
            member.LastName,
            member.FirstName,
            member.MiddleName,
            member.Position,
            member.DocumentNumber,
            Status = member.Status.ToString()
        });
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, CrewMember updatedMember)
    {
        var member = await _context.CrewMembers.FindAsync(id);

        if (member == null)
            return NotFound(new { message = "Член экипажа не найден." });

        if (string.IsNullOrWhiteSpace(updatedMember.LastName) ||
            string.IsNullOrWhiteSpace(updatedMember.FirstName) ||
            string.IsNullOrWhiteSpace(updatedMember.Position) ||
            string.IsNullOrWhiteSpace(updatedMember.DocumentNumber))
        {
            return BadRequest(new
            {
                message = "Заполните фамилию, имя, должность и номер документа."
            });
        }

        if (!Enum.IsDefined(updatedMember.Status))
            return BadRequest(new { message = "Указан неизвестный статус." });

        var documentExists = await _context.CrewMembers
            .AnyAsync(m => m.Id != id &&
                           m.DocumentNumber == updatedMember.DocumentNumber);

        if (documentExists)
            return Conflict(new { message = "Такой номер документа уже используется." });

        var isAssigned = await _context.ShipTeams
            .AnyAsync(t => t.EndDate == null &&
                           t.CrewMembers.Any(c => c.Id == id));

        if (isAssigned && updatedMember.Status != CrewMemberStatus.Assigned)
            return BadRequest(new
            {
                message = "Нельзя изменить статус: член экипажа состоит в действующей команде."
            });

        if (!isAssigned && updatedMember.Status == CrewMemberStatus.Assigned)
            return BadRequest(new
            {
                message = "Статус Assigned устанавливается автоматически при назначении в команду."
            });

        member.LastName = updatedMember.LastName.Trim();
        member.FirstName = updatedMember.FirstName.Trim();
        member.MiddleName = updatedMember.MiddleName?.Trim() ?? string.Empty;
        member.Position = updatedMember.Position.Trim();
        member.DocumentNumber = updatedMember.DocumentNumber.Trim();

        if (!isAssigned)
            member.Status = updatedMember.Status;

        await _context.SaveChangesAsync();

        return Ok(new { message = "Данные члена экипажа обновлены." });
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var member = await _context.CrewMembers.FindAsync(id);

        if (member == null)
            return NotFound(new { message = "Член экипажа не найден." });

        var isAssigned = await _context.ShipTeams
            .AnyAsync(t => t.EndDate == null &&
                           t.CrewMembers.Any(c => c.Id == id));

        if (isAssigned)
            return BadRequest(new
            {
                message = "Нельзя удалить члена экипажа, состоящего в действующей команде."
            });

        _context.CrewMembers.Remove(member);
        await _context.SaveChangesAsync();

        return Ok(new { message = "Член экипажа удалён." });
    }
}
