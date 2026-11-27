using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MarineTransport.ReferenceData.Data;
using MarineTransport.ReferenceData.Models;

namespace MarineTransport.ReferenceData.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CrewMembersController : ControllerBase
{
    private readonly ReferenceDataContext _context;

    public CrewMembersController(ReferenceDataContext context)
    {
        _context = context;
    }

    // GET: api/crewmembers
    [HttpGet]
    public async Task<ActionResult<IEnumerable<CrewMember>>> GetCrewMembers()
    {
        return await _context.CrewMembers.ToListAsync();
    }

    // GET: api/crewmembers/5
    [HttpGet("{id}")]
    public async Task<ActionResult<CrewMember>> GetCrewMember(int id)
    {
        var crewMember = await _context.CrewMembers.FindAsync(id);

        if (crewMember == null)
        {
            return NotFound();
        }

        return crewMember;
    }

    // POST: api/crewmembers
    [HttpPost]
    public async Task<ActionResult<CrewMember>> PostCrewMember(
        CrewMember crewMember)
    {
        _context.CrewMembers.Add(crewMember);
        await _context.SaveChangesAsync();

        return CreatedAtAction(
            nameof(GetCrewMember),
            new { id = crewMember.Id },
            crewMember
        );
    }

    // PUT: api/crewmembers/5
    [HttpPut("{id}")]
    public async Task<IActionResult> PutCrewMember(
        int id, CrewMember crewMember)
    {
        if (id != crewMember.Id)
        {
            return BadRequest();
        }

        var existingCrewMember =
            await _context.CrewMembers.FindAsync(id);

        if (existingCrewMember == null)
        {
            return NotFound();
        }

        existingCrewMember.FullName = crewMember.FullName;
        existingCrewMember.Position = crewMember.Position;
        existingCrewMember.Citizenship = crewMember.Citizenship;
        existingCrewMember.ExperienceYears = crewMember.ExperienceYears;
        existingCrewMember.ShipId = crewMember.ShipId;

        await _context.SaveChangesAsync();

        return NoContent();
    }

    // DELETE: api/crewmembers/5
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteCrewMember(int id)
    {
        var crewMember =
            await _context.CrewMembers.FindAsync(id);

        if (crewMember == null)
        {
            return NotFound();
        }

        _context.CrewMembers.Remove(crewMember);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}