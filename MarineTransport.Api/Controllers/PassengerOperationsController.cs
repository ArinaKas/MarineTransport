using MarineTransport.Api.Data;
using MarineTransport.Api.DTOs;
using MarineTransport.Api.Enums;
using MarineTransport.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MarineTransport.Api.Controllers;

[ApiController]
[Route("api/passenger-operations")]
[Authorize(Policy = "DispatcherOnly")]
public class PassengerOperationsController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public PassengerOperationsController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var operations = await _context.PassengerOperations
            .OrderByDescending(o => o.DateTime)
            .Select(o => new
            {
                o.Id,
                o.TripId,
                TripNumber = o.Trip.Number,
                o.PassengerCount,
                o.OperationType,
                o.DateTime
            })
            .ToListAsync();

        return Ok(operations);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var operation = await _context.PassengerOperations
            .Where(o => o.Id == id)
            .Select(o => new
            {
                o.Id,
                o.TripId,
                TripNumber = o.Trip.Number,
                o.PassengerCount,
                o.OperationType,
                o.DateTime
            })
            .FirstOrDefaultAsync();

        if (operation == null)
            return NotFound(new { message = "Пассажирская операция не найдена." });

        return Ok(operation);
    }

    [HttpGet("trip/{tripId:int}")]
    public async Task<IActionResult> GetByTrip(int tripId)
    {
        var tripExists = await _context.Trips
            .AnyAsync(t => t.Id == tripId);

        if (!tripExists)
            return NotFound(new { message = "Рейс не найден." });

        var operations = await _context.PassengerOperations
            .Where(o => o.TripId == tripId)
            .OrderBy(o => o.DateTime)
            .Select(o => new
            {
                o.Id,
                o.TripId,
                o.PassengerCount,
                o.OperationType,
                o.DateTime
            })
            .ToListAsync();

        return Ok(operations);
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreatePassengerOperationDto dto)
    {
        if (dto.PassengerCount <= 0)
            return BadRequest(new
            {
                message = "Количество пассажиров должно быть больше нуля."
            });

        if (!Enum.IsDefined(typeof(PassengerOperationType), dto.OperationType))
            return BadRequest(new
            {
                message = "Некорректный тип пассажирской операции."
            });

        var trip = await _context.Trips
            .FirstOrDefaultAsync(t => t.Id == dto.TripId);

        if (trip == null)
            return NotFound(new { message = "Рейс не найден." });

        if (trip.TripType != TripType.Passenger &&
            trip.TripType != TripType.Mixed)
        {
            return BadRequest(new
            {
                message = "Этот рейс не предназначен для перевозки пассажиров."
            });
        }

        if (trip.Status != TripStatus.Loading &&
            trip.Status != TripStatus.InProgress)
        {
            return BadRequest(new
            {
                message = "Пассажирские операции разрешены только во время посадки или выполнения рейса."
            });
        }

        var operation = new PassengerOperation
        {
            TripId = dto.TripId,
            PassengerCount = dto.PassengerCount,
            OperationType = dto.OperationType,
            DateTime = DateTime.UtcNow
        };

        _context.PassengerOperations.Add(operation);
        await _context.SaveChangesAsync();

        return CreatedAtAction(
            nameof(GetById),
            new { id = operation.Id },
            new
            {
                operation.Id,
                operation.TripId,
                operation.PassengerCount,
                operation.OperationType,
                operation.DateTime
            });
    }
}
