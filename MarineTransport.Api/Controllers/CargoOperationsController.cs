using MarineTransport.Api.Data;
using MarineTransport.Api.DTOs;
using MarineTransport.Api.Enums;
using MarineTransport.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MarineTransport.Api.Controllers;

[ApiController]
[Route("api/cargo-operations")]
[Authorize(Policy = "DispatcherOnly")]
public class CargoOperationsController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public CargoOperationsController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var operations = await _context.CargoOperations
            .Include(o => o.Trip)
            .OrderByDescending(o => o.DateTime)
            .Select(o => new
            {
                o.Id,
                o.TripId,
                TripNumber = o.Trip.Number,
                o.CargoName,
                o.Quantity,
                o.Unit,
                o.OperationType,
                o.DateTime
            })
            .ToListAsync();

        return Ok(operations);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var operation = await _context.CargoOperations
            .Where(o => o.Id == id)
            .Select(o => new
            {
                o.Id,
                o.TripId,
                TripNumber = o.Trip.Number,
                o.CargoName,
                o.Quantity,
                o.Unit,
                o.OperationType,
                o.DateTime
            })
            .FirstOrDefaultAsync();

        if (operation == null)
            return NotFound(new { message = "Грузовая операция не найдена." });

        return Ok(operation);
    }

    [HttpGet("trip/{tripId:int}")]
    public async Task<IActionResult> GetByTrip(int tripId)
    {
        var tripExists = await _context.Trips
            .AnyAsync(t => t.Id == tripId);

        if (!tripExists)
            return NotFound(new { message = "Рейс не найден." });

        var operations = await _context.CargoOperations
            .Where(o => o.TripId == tripId)
            .OrderBy(o => o.DateTime)
            .Select(o => new
            {
                o.Id,
                o.TripId,
                o.CargoName,
                o.Quantity,
                o.Unit,
                o.OperationType,
                o.DateTime
            })
            .ToListAsync();

        return Ok(operations);
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateCargoOperationDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.CargoName))
            return BadRequest(new { message = "Укажите наименование груза." });

        if (dto.Quantity <= 0)
            return BadRequest(new { message = "Количество груза должно быть больше нуля." });

        if (string.IsNullOrWhiteSpace(dto.Unit))
            return BadRequest(new { message = "Укажите единицу измерения." });

        if (!Enum.IsDefined(typeof(CargoOperationType), dto.OperationType))
            return BadRequest(new { message = "Некорректный тип грузовой операции." });

        var trip = await _context.Trips
            .FirstOrDefaultAsync(t => t.Id == dto.TripId);

        if (trip == null)
            return NotFound(new { message = "Рейс не найден." });

        if (trip.TripType != TripType.Cargo &&
            trip.TripType != TripType.Mixed)
        {
            return BadRequest(new
            {
                message = "Этот рейс не предназначен для перевозки грузов."
            });
        }

        if (trip.Status != TripStatus.Loading &&
            trip.Status != TripStatus.InProgress)
        {
            return BadRequest(new
            {
                message = "Грузовые операции разрешены только во время погрузки или выполнения рейса."
            });
        }

        var operation = new CargoOperation
        {
            TripId = dto.TripId,
            CargoName = dto.CargoName.Trim(),
            Quantity = dto.Quantity,
            Unit = dto.Unit.Trim(),
            OperationType = dto.OperationType,
            DateTime = DateTime.UtcNow
        };

        _context.CargoOperations.Add(operation);
        await _context.SaveChangesAsync();

        return CreatedAtAction(
            nameof(GetById),
            new { id = operation.Id },
            new
            {
                operation.Id,
                operation.TripId,
                operation.CargoName,
                operation.Quantity,
                operation.Unit,
                operation.OperationType,
                operation.DateTime
            });
    }
}
