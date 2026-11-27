
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MarineTransport.Voyages.Data;
using VoyageRoute = MarineTransport.Voyages.Models.Route;

namespace MarineTransport.Voyages.Controllers;

[ApiController]
[Route("api/[controller]")]
public class RoutesController : ControllerBase
{
    private readonly VoyagesContext _context;

    public RoutesController(VoyagesContext context)
    {
        _context = context;
    }

    // Получение всех маршрутов
    [HttpGet]
    public async Task<ActionResult<IEnumerable<VoyageRoute>>> GetRoutes()
    {
        return await _context.Routes.ToListAsync();
    }

    // Получение маршрута по ID
    [HttpGet("{id}")]
    public async Task<ActionResult<VoyageRoute>> GetRoute(int id)
    {
        var route = await _context.Routes.FindAsync(id);

        if (route == null)
        {
            return NotFound();
        }

        return route;
    }

    // Добавление нового маршрута
    [HttpPost]
    public async Task<ActionResult<VoyageRoute>> CreateRoute(VoyageRoute route)
    {
        _context.Routes.Add(route);
        await _context.SaveChangesAsync();

        return CreatedAtAction(
            nameof(GetRoute),
            new { id = route.Id },
            route);
    }

    // Изменение маршрута
    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateRoute(int id, VoyageRoute route)
    {
        if (id != route.Id)
        {
            return BadRequest();
        }

        _context.Entry(route).State = EntityState.Modified;

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            if (!await _context.Routes.AnyAsync(r => r.Id == id))
            {
                return NotFound();
            }

            throw;
        }

        return NoContent();
    }

    // Удаление маршрута
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteRoute(int id)
    {
        var route = await _context.Routes.FindAsync(id);

        if (route == null)
        {
            return NotFound();
        }

        _context.Routes.Remove(route);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}
