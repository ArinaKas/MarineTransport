using MarineTransport.Api.Controllers;
using MarineTransport.Api.Data;
using MarineTransport.Api.DTOs;
using MarineTransport.Api.Enums;
using MarineTransport.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace MarineTransport.Tests;

/// <summary>
/// Тесты контроллеров на изолированной in-memory базе SQLite.
/// Каждый тест создаёт собственный экземпляр БД, поэтому тесты
/// не влияют друг на друга и не меняют рабочую базу marine_transport.db.
/// </summary>
public class ControllersTests
{
    private static ApplicationDbContext CreateContext()
    {
        var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(connection)
            .Options;

        var context = new ApplicationDbContext(options);
        context.Database.EnsureCreated();
        return context;
    }

    private static CreatePortDto NewPort(string name = "Мурманск") => new()
    {
        Name = name,
        Country = "Россия",
        Address = "ул. Приморская, 1"
    };

    private static CreateShipDto NewShip(string number = "REG-001") => new()
    {
        RegistrationNumber = number,
        Name = "Арктика",
        ShipType = ShipType.Cargo,
        ShipStatus = ShipStatus.Available,
        CargoCapacity = 5000.50m,
        PassengerCapacity = 20
    };

    // ---------------- Ports ----------------

    [Fact]
    public async Task CreatePort_WithValidData_ReturnsCreatedAndSavesPort()
    {
        using var context = CreateContext();
        var controller = new PortsController(context);

        var result = await controller.CreatePort(NewPort());

        var created = Assert.IsType<CreatedAtActionResult>(result.Result);
        var port = Assert.IsType<PortDto>(created.Value);
        Assert.True(port.Id > 0);
        Assert.Equal("Мурманск", port.Name);
        Assert.Equal("Россия", port.Country);
        Assert.Equal(1, await context.Ports.CountAsync());
    }

    [Fact]
    public async Task CreatePort_WithEmptyFields_ReturnsBadRequest()
    {
        using var context = CreateContext();
        var controller = new PortsController(context);

        var result = await controller.CreatePort(new CreatePortDto());

        Assert.IsType<BadRequestObjectResult>(result.Result);
        Assert.Empty(await context.Ports.ToListAsync());
    }

    [Fact]
    public async Task GetPort_WhenPortExists_ReturnsPort()
    {
        using var context = CreateContext();
        context.Ports.Add(new Port
        {
            Name = "Санкт-Петербург", Country = "Россия", Address = "Набережная, 1"
        });
        await context.SaveChangesAsync();
        var controller = new PortsController(context);

        var result = await controller.GetPort(1);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var port = Assert.IsType<PortDto>(ok.Value);
        Assert.Equal("Санкт-Петербург", port.Name);
    }

    [Fact]
    public async Task GetPort_WhenPortDoesNotExist_ReturnsNotFound()
    {
        using var context = CreateContext();
        var controller = new PortsController(context);

        var result = await controller.GetPort(999);

        Assert.IsType<NotFoundResult>(result.Result);
    }

    [Fact]
    public async Task UpdatePort_ChangesExistingPort()
    {
        using var context = CreateContext();
        context.Ports.Add(new Port
        {
            Name = "Старый порт", Country = "Россия", Address = "Старый адрес"
        });
        await context.SaveChangesAsync();
        var controller = new PortsController(context);

        var result = await controller.UpdatePort(1, NewPort("Новый порт"));

        Assert.IsType<NoContentResult>(result);
        var port = await context.Ports.AsNoTracking().SingleAsync();
        Assert.Equal("Новый порт", port.Name);
    }

    [Fact]
    public async Task DeletePort_RemovesPort()
    {
        using var context = CreateContext();
        context.Ports.Add(NewPortEntity());
        await context.SaveChangesAsync();
        var controller = new PortsController(context);

        var result = await controller.DeletePort(1);

        Assert.IsType<NoContentResult>(result);
        Assert.Empty(await context.Ports.ToListAsync());
    }

    // ---------------- Ships ----------------

    [Fact]
    public async Task GetShips_ReturnsAllShips()
    {
        using var context = CreateContext();
        context.Ships.AddRange(
            new Ship { RegistrationNumber = "REG-001", Name = "Арктика" },
            new Ship { RegistrationNumber = "REG-002", Name = "Балтика" });
        await context.SaveChangesAsync();
        var controller = new ShipsController(context);

        var result = await controller.GetShips();

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var ships = Assert.IsAssignableFrom<IEnumerable<ShipDto>>(ok.Value);
        Assert.Equal(2, ships.Count());
    }

    [Fact]
    public async Task GetShip_WhenShipDoesNotExist_ReturnsNotFound()
    {
        using var context = CreateContext();
        var controller = new ShipsController(context);

        var result = await controller.GetShip(999);

        Assert.IsType<NotFoundResult>(result.Result);
    }

    [Fact]
    public async Task CreateShip_WithValidData_ReturnsCreated()
    {
        using var context = CreateContext();
        var controller = new ShipsController(context);

        var result = await controller.CreateShip(NewShip());

        var created = Assert.IsType<CreatedAtActionResult>(result.Result);
        var ship = Assert.IsType<ShipDto>(created.Value);
        Assert.True(ship.Id > 0);
        Assert.Equal("REG-001", ship.RegistrationNumber);
        Assert.Equal(ShipType.Cargo, ship.ShipType);
        Assert.Equal(5000.50m, ship.CargoCapacity);
        Assert.Equal(1, await context.Ships.CountAsync());
    }

    [Fact]
    public async Task CreateShip_WithNegativeCapacity_ReturnsBadRequest()
    {
        using var context = CreateContext();
        var controller = new ShipsController(context);
        var dto = NewShip();
        dto.CargoCapacity = -1;

        var result = await controller.CreateShip(dto);

        Assert.IsType<BadRequestObjectResult>(result.Result);
        Assert.Empty(await context.Ships.ToListAsync());
    }

    [Fact]
    public async Task CreateShip_WithDuplicateRegistrationNumber_ReturnsConflict()
    {
        using var context = CreateContext();
        context.Ships.Add(new Ship { RegistrationNumber = "REG-001", Name = "Уже есть" });
        await context.SaveChangesAsync();
        var controller = new ShipsController(context);

        var result = await controller.CreateShip(NewShip("REG-001"));

        Assert.IsType<ConflictObjectResult>(result.Result);
        Assert.Equal(1, await context.Ships.CountAsync());
    }

    [Fact]
    public async Task UpdateShip_ChangesExistingShip()
    {
        using var context = CreateContext();
        context.Ships.Add(new Ship { RegistrationNumber = "REG-001", Name = "Старое имя" });
        await context.SaveChangesAsync();
        var controller = new ShipsController(context);
        var dto = NewShip();
        dto.Name = "Новое имя";
        dto.PassengerCapacity = 75;

        var result = await controller.UpdateShip(1, dto);

        Assert.IsType<NoContentResult>(result);
        var ship = await context.Ships.AsNoTracking().SingleAsync();
        Assert.Equal("Новое имя", ship.Name);
        Assert.Equal(75, ship.PassengerCapacity);
    }

    [Fact]
    public async Task DeleteShip_WhenNoRelatedRecords_RemovesShip()
    {
        using var context = CreateContext();
        context.Ships.Add(new Ship { RegistrationNumber = "REG-001", Name = "Арктика" });
        await context.SaveChangesAsync();
        var controller = new ShipsController(context);

        var result = await controller.DeleteShip(1);

        Assert.IsType<NoContentResult>(result);
        Assert.Empty(await context.Ships.ToListAsync());
    }

    [Fact]
    public async Task DeleteShip_WhenShipHasTrips_ReturnsConflict()
    {
        using var context = CreateContext();
        context.Ships.Add(new Ship { RegistrationNumber = "REG-001", Name = "Арктика" });
        context.Routes.Add(new Route { Name = "Мурманск — Архангельск" });
        await context.SaveChangesAsync();
        context.Trips.Add(new Trip
        {
            Number = "TRIP-001",
            ShipId = 1,
            RouteId = 1,
            DepartureDateTime = new DateTime(2026, 11, 20),
            PlannedArrivalDateTime = new DateTime(2026, 11, 25)
        });
        await context.SaveChangesAsync();

        // В реальном API контроллер получает новый DbContext на запрос,
        // поэтому связанные рейсы не находятся в change tracker.
        context.ChangeTracker.Clear();
        var controller = new ShipsController(context);

        var result = await controller.DeleteShip(1);

        Assert.IsType<ConflictObjectResult>(result);
        Assert.Single(await context.Ships.ToListAsync());
    }

    private static Port NewPortEntity() => new()
    {
        Name = "Мурманск", Country = "Россия", Address = "ул. Приморская, 1"
    };
}
