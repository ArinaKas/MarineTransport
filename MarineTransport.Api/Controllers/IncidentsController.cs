using System.Security.Claims;
using MarineTransport.Api.Data;
using MarineTransport.Api.DTOs;
using MarineTransport.Api.Enums;
using MarineTransport.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MarineTransport.Api.Controllers;

[ApiController]
[Route("api/incidents")]
[Authorize]
public class IncidentsController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public IncidentsController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var query = _context.Incidents
            .Include(i => i.Trip)
            .AsQueryable();

        if (User.IsInRole(nameof(UserRole.Captain)))
        {
            var captainId = GetCurrentUserId();

            query = query.Where(i => i.Trip.CaptainId == captainId);
        }
        else if (!User.IsInRole(nameof(UserRole.Dispatcher)))
        {
            return Forbid();
        }

        var incidents = await query
            .OrderByDescending(i => i.DateTime)
            .Select(i => new
            {
                i.Id,
                i.TripId,
                TripNumber = i.Trip.Number,
                i.Type,
                i.Description,
                i.DateTime,
                i.Status,
                i.ResolutionDescription
            })
            .ToListAsync();

        return Ok(incidents);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var incident = await _context.Incidents
            .Where(i => i.Id == id)
            .Select(i => new
            {
                i.Id,
                i.TripId,
                TripNumber = i.Trip.Number,
                CaptainId = i.Trip.CaptainId,
                i.Type,
                i.Description,
                i.DateTime,
                i.Status,
                i.ResolutionDescription
            })
            .FirstOrDefaultAsync();

        if (incident == null)
            return NotFound(new { message = "Происшествие не найдено." });

        if (User.IsInRole(nameof(UserRole.Captain)) &&
            incident.CaptainId != GetCurrentUserId())
        {
            return Forbid();
        }

        if (!User.IsInRole(nameof(UserRole.Captain)) &&
            !User.IsInRole(nameof(UserRole.Dispatcher)))
        {
            return Forbid();
        }

        return Ok(new
        {
            incident.Id,
            incident.TripId,
            incident.TripNumber,
            incident.Type,
            incident.Description,
            incident.DateTime,
            incident.Status,
            incident.ResolutionDescription
        });
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateIncidentDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Description))
            return BadRequest(new
            {
                message = "Укажите описание происшествия."
            });

        if (!Enum.IsDefined(typeof(IncidentType), dto.Type))
            return BadRequest(new
            {
                message = "Некорректный тип происшествия."
            });

        var trip = await _context.Trips
            .FirstOrDefaultAsync(t => t.Id == dto.TripId);

        if (trip == null)
            return NotFound(new { message = "Рейс не найден." });

        if (User.IsInRole(nameof(UserRole.Captain)))
        {
            if (trip.CaptainId != GetCurrentUserId())
                return Forbid();
        }
        else if (!User.IsInRole(nameof(UserRole.Dispatcher)))
        {
            return Forbid();
        }

        if (trip.Status == TripStatus.Completed ||
            trip.Status == TripStatus.Cancelled ||
            trip.Status == TripStatus.Interrupted)
        {
            return BadRequest(new
            {
                message = "Нельзя регистрировать происшествия по завершённому или отменённому рейсу."
            });
        }

        var incident = new Incident
        {
            TripId = dto.TripId,
            Type = dto.Type,
            Description = dto.Description.Trim(),
            DateTime = DateTime.UtcNow,
            Status = IncidentStatus.Open
        };

        _context.Incidents.Add(incident);

        if (dto.Type == IncidentType.Delay &&
            (trip.Status == TripStatus.Ready ||
             trip.Status == TripStatus.InProgress))
        {
            trip.Status = TripStatus.Delayed;
        }

        await _context.SaveChangesAsync();

        return CreatedAtAction(
            nameof(GetById),
            new { id = incident.Id },
            new
            {
                incident.Id,
                incident.TripId,
                incident.Type,
                incident.Description,
                incident.DateTime,
                incident.Status
            });
    }

    [HttpPut("{id:int}/resolve")]
    [Authorize(Policy = "DispatcherOnly")]
    public async Task<IActionResult> Resolve(
        int id,
        ResolveIncidentDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.ResolutionDescription))
            return BadRequest(new
            {
                message = "Укажите описание выполненных действий."
            });

        var incident = await _context.Incidents
            .FirstOrDefaultAsync(i => i.Id == id);

        if (incident == null)
            return NotFound(new { message = "Происшествие не найдено." });

        if (incident.Status == IncidentStatus.Resolved)
            return BadRequest(new
            {
                message = "Это происшествие уже закрыто."
            });

        incident.Status = IncidentStatus.Resolved;
        incident.ResolutionDescription =
            dto.ResolutionDescription.Trim();

        await _context.SaveChangesAsync();

        return Ok(new
        {
            message = "Происшествие успешно закрыто.",
            incident.Id,
            incident.Status,
            incident.ResolutionDescription
        });
    }

    private int GetCurrentUserId()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        return int.TryParse(userId, out var id) ? id : 0;
    }
}
