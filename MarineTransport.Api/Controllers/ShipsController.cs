using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MarineTransport.Api.Data;
using MarineTransport.Api.DTOs;
using MarineTransport.Api.Models;
using Microsoft.AspNetCore.Authorization;
using MarineTransport.Api.Enums;

namespace MarineTransport.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = "DispatcherOnly")]
public class ShipsController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public ShipsController(ApplicationDbContext context)
    {
        _context = context;
    }

    // Получение всех судов
    [HttpGet]
    public async Task<ActionResult<IEnumerable<ShipDto>>> GetShips()
    {
        var ships = await _context.Ships
            .Select(ship => new ShipDto
            {
                Id = ship.Id,
                RegistrationNumber = ship.RegistrationNumber,
                Name = ship.Name,
                ShipType = ship.ShipType,
                CargoCapacity = ship.CargoCapacity,
                PassengerCapacity = ship.PassengerCapacity,
                ShipStatus = ship.ShipStatus
            })
            .ToListAsync();

        return Ok(ships);
    }

    // Получение судна по ID
    [HttpGet("{id}")]
    public async Task<ActionResult<ShipDto>> GetShip(int id)
    {
        var ship = await _context.Ships
            .Where(ship => ship.Id == id)
            .Select(ship => new ShipDto
            {
                Id = ship.Id,
                RegistrationNumber = ship.RegistrationNumber,
                Name = ship.Name,
                ShipType = ship.ShipType,
                CargoCapacity = ship.CargoCapacity,
                PassengerCapacity = ship.PassengerCapacity,
                ShipStatus = ship.ShipStatus
            })
            .FirstOrDefaultAsync();

        if (ship == null)
        {
            return NotFound();
        }

        return Ok(ship);
    }

    // Добавление судна
    [HttpPost]
    public async Task<ActionResult<ShipDto>> CreateShip(
        CreateShipDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.RegistrationNumber) ||
            string.IsNullOrWhiteSpace(dto.Name))
        {
            return BadRequest(new
            {
                message = "Название и регистрационный номер обязательны."
            });
        }

        var registrationNumber = dto.RegistrationNumber.Trim();
        var shipName = dto.Name.Trim();

        if (!Enum.IsDefined(dto.ShipType))
        {
            return BadRequest(new
            {
                message = "Указан неизвестный тип судна."
            });
        }

        if (dto.CargoCapacity < 0 || dto.PassengerCapacity < 0)
        {
            return BadRequest(new
            {
                message = "Вместимость не может быть отрицательной."
            });
        }

        if (dto.ShipType == ShipType.Cargo &&
            dto.PassengerCapacity != 0)
        {
            return BadRequest(new
            {
                message = "Грузовое судно не может иметь пассажировместимость."
            });
        }

        if (dto.ShipType == ShipType.Passenger &&
            dto.CargoCapacity != 0)
        {
            return BadRequest(new
            {
                message = "Пассажирское судно не может иметь грузовую вместимость."
            });
        }

        bool numberExists = await _context.Ships
            .AnyAsync(ship =>
                ship.RegistrationNumber.Trim().ToUpper() ==
                registrationNumber.ToUpper());

        if (numberExists)
        {
            return Conflict(new
            {
                message = "Судно с таким регистрационным номером уже существует."
            });
        }

        var ship = new Ship
        {
            RegistrationNumber = registrationNumber,
            Name = shipName,
            ShipType = dto.ShipType,
            CargoCapacity = dto.CargoCapacity,
            PassengerCapacity = dto.PassengerCapacity,
            ShipStatus = dto.ShipStatus
        };

        _context.Ships.Add(ship);

        await _context.SaveChangesAsync();

        var result = new ShipDto
        {
            Id = ship.Id,
            RegistrationNumber = ship.RegistrationNumber,
            Name = ship.Name,
            ShipType = ship.ShipType,
            CargoCapacity = ship.CargoCapacity,
            PassengerCapacity = ship.PassengerCapacity,
            ShipStatus = ship.ShipStatus
        };

        return CreatedAtAction(
            nameof(GetShip),
            new { id = ship.Id },
            result);
    }

    // Изменение судна
    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateShip(
        int id,
        CreateShipDto dto)
    {
        var ship = await _context.Ships.FindAsync(id);

        if (ship == null)
        {
            return NotFound();
        }

        if (string.IsNullOrWhiteSpace(dto.RegistrationNumber) ||
            string.IsNullOrWhiteSpace(dto.Name))
        {
            return BadRequest(new
            {
                message = "Название и регистрационный номер обязательны."
            });
        }

        var registrationNumber = dto.RegistrationNumber.Trim();
        var shipName = dto.Name.Trim();

        if (!Enum.IsDefined(dto.ShipType))
        {
            return BadRequest(new
            {
                message = "Указан неизвестный тип судна."
            });
        }

        if (dto.CargoCapacity < 0 || dto.PassengerCapacity < 0)
        {
            return BadRequest(new
            {
                message = "Вместимость не может быть отрицательной."
            });
        }

        if (dto.ShipType == ShipType.Cargo &&
            dto.PassengerCapacity != 0)
        {
            return BadRequest(new
            {
                message = "Грузовое судно не может иметь пассажировместимость."
            });
        }

        if (dto.ShipType == ShipType.Passenger &&
            dto.CargoCapacity != 0)
        {
            return BadRequest(new
            {
                message = "Пассажирское судно не может иметь грузовую вместимость."
            });
        }

        bool numberExists = await _context.Ships
            .AnyAsync(existingShip =>
                existingShip.RegistrationNumber.Trim().ToUpper() ==
                    registrationNumber.ToUpper() &&
                existingShip.Id != id);

        if (numberExists)
        {
            return Conflict(new
            {
                message = "Судно с таким регистрационным номером уже существует."
            });
        }

        ship.RegistrationNumber = registrationNumber;
        ship.Name = shipName;
        ship.ShipType = dto.ShipType;
        ship.CargoCapacity = dto.CargoCapacity;
        ship.PassengerCapacity = dto.PassengerCapacity;
        ship.ShipStatus = dto.ShipStatus;

        await _context.SaveChangesAsync();

        return NoContent();
    }

    // Удаление судна
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteShip(int id)
    {
        var ship = await _context.Ships.FindAsync(id);

        if (ship == null)
        {
            return NotFound();
        }

        _context.Ships.Remove(ship);

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return Conflict(
                "Невозможно удалить судно: с ним связаны другие записи.");
        }

        return NoContent();
    }
}
