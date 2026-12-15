using MarineTransport.Api.Data;
using MarineTransport.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Route = MarineTransport.Api.Models.Route;


namespace MarineTransport.Api.Controllers;

[ApiController]
[Route("api/routes")]
[Authorize(Policy = "DispatcherOnly")]
public class RoutesController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public RoutesController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var routes = await _context.Routes
            .AsNoTracking()
            .Include(r => r.Stops)
                .ThenInclude(s => s.Port)
            .OrderBy(r => r.Name)
            .Select(r => new
            {
                r.Id,
                r.Name,
                r.Description,
                Stops = r.Stops
                    .OrderBy(s => s.SequenceNumber)
                    .Select(s => new
                    {
                        s.Id,
                        s.PortId,
                        PortName = s.Port.Name,
                        s.SequenceNumber
                    })
            })
            .ToListAsync();

        return Ok(routes);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var route = await _context.Routes
            .AsNoTracking()
            .Include(r => r.Stops)
                .ThenInclude(s => s.Port)
            .Where(r => r.Id == id)
            .Select(r => new
            {
                r.Id,
                r.Name,
                r.Description,
                Stops = r.Stops
                    .OrderBy(s => s.SequenceNumber)
                    .Select(s => new
                    {
                        s.Id,
                        s.PortId,
                        PortName = s.Port.Name,
                        PortCountry = s.Port.Country,
                        s.SequenceNumber
                    })
            })
            .FirstOrDefaultAsync();

        if (route == null)
            return NotFound(new { message = "Маршрут не найден." });

        return Ok(route);
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateRouteDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
            return BadRequest(new { message = "Укажите название маршрута." });

        var route = new Route
        {
            Name = dto.Name.Trim(),
            Description = dto.Description?.Trim() ?? string.Empty
        };

        await _context.Routes.AddAsync(route);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = route.Id }, new
        {
            route.Id,
            route.Name,
            route.Description
        });
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, UpdateRouteDto dto)
    {
        var route = await _context.Routes.FindAsync(id);

        if (route == null)
            return NotFound(new { message = "Маршрут не найден." });

        if (string.IsNullOrWhiteSpace(dto.Name))
            return BadRequest(new { message = "Укажите название маршрута." });

        route.Name = dto.Name.Trim();
        route.Description = dto.Description?.Trim() ?? string.Empty;

        await _context.SaveChangesAsync();

        return Ok(new { message = "Маршрут обновлён." });
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var route = await _context.Routes
            .Include(r => r.Stops)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (route == null)
            return NotFound(new { message = "Маршрут не найден." });

        var hasTrips = await _context.Trips
            .AnyAsync(t => t.RouteId == id);

        if (hasTrips)
            return BadRequest(new
            {
                message = "Нельзя удалить маршрут, по которому зарегистрированы рейсы."
            });

        _context.RouteStops.RemoveRange(route.Stops);
        _context.Routes.Remove(route);

        await _context.SaveChangesAsync();

        return Ok(new { message = "Маршрут удалён." });
    }

    [HttpPost("{id:int}/stops")]
    public async Task<IActionResult> AddStop(int id, AddRouteStopDto dto)
    {
        var route = await _context.Routes
            .Include(r => r.Stops)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (route == null)
            return NotFound(new { message = "Маршрут не найден." });

        if (dto.PortId <= 0)
            return BadRequest(new { message = "Укажите корректный идентификатор порта." });

        if (dto.SequenceNumber <= 0)
            return BadRequest(new { message = "Номер остановки должен быть положительным." });

        var portExists = await _context.Ports
            .AnyAsync(p => p.Id == dto.PortId);

        if (!portExists)
            return BadRequest(new { message = "Указанный порт не найден." });

        if (route.Stops.Any(s => s.PortId == dto.PortId))
            return Conflict(new { message = "Этот порт уже есть в маршруте." });

        var sequence = Math.Min(dto.SequenceNumber, route.Stops.Count + 1);

        foreach (var stop in route.Stops
                     .Where(s => s.SequenceNumber >= sequence))
        {
            stop.SequenceNumber++;
        }

        var newStop = new RouteStop
        {
            RouteId = id,
            PortId = dto.PortId,
            SequenceNumber = sequence
        };

        await _context.RouteStops.AddAsync(newStop);
        await _context.SaveChangesAsync();

        return Ok(new
        {
            message = "Остановка добавлена в маршрут.",
            newStop.Id,
            newStop.PortId,
            newStop.SequenceNumber
        });
    }

    [HttpPut("{id:int}/stops/{stopId:int}")]
    public async Task<IActionResult> UpdateStop(
        int id,
        int stopId,
        UpdateRouteStopDto dto)
    {
        var route = await _context.Routes
            .Include(r => r.Stops)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (route == null)
            return NotFound(new { message = "Маршрут не найден." });

        var stop = route.Stops.FirstOrDefault(s => s.Id == stopId);

        if (stop == null)
            return NotFound(new { message = "Остановка не найдена." });

        if (dto.SequenceNumber <= 0)
            return BadRequest(new { message = "Номер остановки должен быть положительным." });

        var newSequence = Math.Min(dto.SequenceNumber, route.Stops.Count);

        var oldSequence = stop.SequenceNumber;

        if (newSequence < oldSequence)
        {
            foreach (var otherStop in route.Stops.Where(s =>
                         s.Id != stopId &&
                         s.SequenceNumber >= newSequence &&
                         s.SequenceNumber < oldSequence))
            {
                otherStop.SequenceNumber++;
            }
        }
        else if (newSequence > oldSequence)
        {
            foreach (var otherStop in route.Stops.Where(s =>
                         s.Id != stopId &&
                         s.SequenceNumber > oldSequence &&
                         s.SequenceNumber <= newSequence))
            {
                otherStop.SequenceNumber--;
            }
        }

        stop.SequenceNumber = newSequence;

        await _context.SaveChangesAsync();

        return Ok(new { message = "Порядок остановок изменён." });
    }

    [HttpDelete("{id:int}/stops/{stopId:int}")]
    public async Task<IActionResult> DeleteStop(int id, int stopId)
    {
        var route = await _context.Routes
            .Include(r => r.Stops)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (route == null)
            return NotFound(new { message = "Маршрут не найден." });

        var stop = route.Stops.FirstOrDefault(s => s.Id == stopId);

        if (stop == null)
            return NotFound(new { message = "Остановка не найдена." });

        var removedSequence = stop.SequenceNumber;

        _context.RouteStops.Remove(stop);

        foreach (var otherStop in route.Stops.Where(s =>
                     s.Id != stopId &&
                     s.SequenceNumber > removedSequence))
        {
            otherStop.SequenceNumber--;
        }

        await _context.SaveChangesAsync();

        return Ok(new { message = "Остановка удалена из маршрута." });
    }
}

public class CreateRouteDto
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}

public class UpdateRouteDto
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}

public class AddRouteStopDto
{
    public int PortId { get; set; }
    public int SequenceNumber { get; set; }
}

public class UpdateRouteStopDto
{
    public int SequenceNumber { get; set; }
}
