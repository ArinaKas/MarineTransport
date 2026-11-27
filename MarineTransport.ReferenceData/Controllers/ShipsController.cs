using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MarineTransport.ReferenceData.Data;
using MarineTransport.ReferenceData.Models;

namespace MarineTransport.ReferenceData.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ShipsController : ControllerBase
{
    private readonly ReferenceDataContext _context;

    public ShipsController(ReferenceDataContext context)
    {
        _context = context;
    }

    // GET: api/ships
    [HttpGet]
    public async Task<ActionResult<IEnumerable<Ship>>> GetShips()
    {
        return await _context.Ships.ToListAsync();
    }

    // GET: api/ships/5
    [HttpGet("{id}")]
    public async Task<ActionResult<Ship>> GetShip(int id)
    {
        var ship = await _context.Ships.FindAsync(id);

        if (ship == null)
        {
            return NotFound();
        }

        return ship;
    }

    // POST: api/ships
    [HttpPost]
    public async Task<ActionResult<Ship>> PostShip(Ship ship)
    {
        _context.Ships.Add(ship);
        await _context.SaveChangesAsync();

        return CreatedAtAction(
            nameof(GetShip),
            new { id = ship.Id },
            ship
        );
    }

    // PUT: api/ships/5
    [HttpPut("{id}")]
    public async Task<IActionResult> PutShip(int id, Ship ship)
    {
        if (id != ship.Id)
        {
            return BadRequest();
        }

        var existingShip = await _context.Ships.FindAsync(id);

        if (existingShip == null)
        {
            return NotFound();
        }

        existingShip.Name = ship.Name;
        existingShip.IMO = ship.IMO;
        existingShip.Type = ship.Type;
        existingShip.Flag = ship.Flag;
        existingShip.YearBuilt = ship.YearBuilt;
        existingShip.DeadweightTonnage = ship.DeadweightTonnage;
        existingShip.Status = ship.Status;

        await _context.SaveChangesAsync();

        return NoContent();
    }

    // DELETE: api/ships/5
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteShip(int id)
    {
        var ship = await _context.Ships.FindAsync(id);

        if (ship == null)
        {
            return NotFound();
        }

        _context.Ships.Remove(ship);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}