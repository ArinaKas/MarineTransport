
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MarineTransport.Voyages.Data;
using MarineTransport.Voyages.Models;

namespace MarineTransport.Voyages.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TripsController : ControllerBase
{
    private readonly VoyagesContext _context;

    public TripsController(VoyagesContext context)
    {
        _context = context;
    }

    // Получение всех рейсов
    [HttpGet]
    public async Task<ActionResult<IEnumerable<Trip>>> GetTrips()
    {
        return await _context.Trips.ToListAsync();
    }

    // Получение рейса по ID
    [HttpGet("{id}")]
    public async Task<ActionResult<Trip>> GetTrip(int id)
    {
        var trip = await _context.Trips.FindAsync(id);

        if (trip == null)
        {
            return NotFound();
        }

        return trip;
    }

    // Добавление нового рейса
    [HttpPost]
    public async Task<ActionResult<Trip>> CreateTrip(Trip trip)
    {
        _context.Trips.Add(trip);
        await _context.SaveChangesAsync();

        return CreatedAtAction(
            nameof(GetTrip),
            new { id = trip.Id },
            trip);
    }

    // Изменение рейса
    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateTrip(int id, Trip trip)
    {
        if (id != trip.Id)
        {
            return BadRequest();
        }

        _context.Entry(trip).State = EntityState.Modified;

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            if (!await _context.Trips.AnyAsync(t => t.Id == id))
            {
                return NotFound();
            }

            throw;
        }

        return NoContent();
    }

    // Удаление рейса
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteTrip(int id)
    {
        var trip = await _context.Trips.FindAsync(id);

        if (trip == null)
        {
            return NotFound();
        }

        _context.Trips.Remove(trip);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}
