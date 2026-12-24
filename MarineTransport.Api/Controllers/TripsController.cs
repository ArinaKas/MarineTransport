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
[Route("api/trips")]
[Authorize]
public class TripsController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public TripsController(ApplicationDbContext context)
    {
        _context = context;
    }

    // Получение списка рейсов
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var query = _context.Trips
            .AsNoTracking()
            .Include(t => t.Ship)
            .Include(t => t.Route)
            .Include(t => t.Captain)
            .AsQueryable();

        if (User.IsInRole("Captain"))
        {
            var captainId = GetCurrentUserId();

            if (captainId == null)
                return Unauthorized();

            query = query.Where(t => t.CaptainId == captainId);
        }
        else if (!User.IsInRole("Dispatcher"))
        {
            return Forbid();
        }

        var trips = await query
            .OrderByDescending(t => t.DepartureDateTime)
            .Select(t => new
            {
                t.Id,
                t.Number,
                t.ShipId,
                ShipName = t.Ship.Name,
                t.RouteId,
                RouteName = t.Route.Name,
                t.CaptainId,
                CaptainLogin = t.Captain == null ? null : t.Captain.Login,
                t.DepartureDateTime,
                t.PlannedArrivalDateTime,
                t.ActualArrivalDateTime,
                TripType = t.TripType.ToString(),
                Status = t.Status.ToString()
            })
            .ToListAsync();

        return Ok(trips);
    }

    // Получение одного рейса
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var trip = await _context.Trips
            .AsNoTracking()
            .Include(t => t.Ship)
                .ThenInclude(s => s.Teams)
                    .ThenInclude(team => team.CrewMembers)
            .Include(t => t.Route)
                .ThenInclude(r => r.Stops)
                    .ThenInclude(stop => stop.Port)
            .Include(t => t.Captain)
            .Include(t => t.MovementRegistrations)
                .ThenInclude(m => m.Port)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (trip == null)
            return NotFound(new { message = "Рейс не найден." });

        if (User.IsInRole("Captain") &&
            trip.CaptainId != GetCurrentUserId())
            return Forbid();

        if (!User.IsInRole("Captain") &&
            !User.IsInRole("Dispatcher"))
            return Forbid();

        return Ok(new
        {
            trip.Id,
            trip.Number,
            trip.ShipId,
            ShipName = trip.Ship.Name,
            ActiveTeam = trip.Ship.Teams
                .Where(team => team.EndDate == null)
                .Select(team => new
                {
                    team.Id,
                    team.AssignmentDate,
                    CrewMembers = team.CrewMembers
                        .OrderBy(member => member.LastName)
                        .ThenBy(member => member.FirstName)
                        .Select(member => new
                        {
                            member.Id,
                            member.LastName,
                            member.FirstName,
                            member.Position
                        })
                        .ToList()
                })
                .FirstOrDefault(),
            trip.RouteId,
            RouteName = trip.Route.Name,
            trip.CaptainId,
            CaptainLogin = trip.Captain?.Login,
            trip.DepartureDateTime,
            trip.PlannedArrivalDateTime,
            trip.ActualArrivalDateTime,
            TripType = trip.TripType.ToString(),
            Status = trip.Status.ToString(),

            Stops = trip.Route.Stops
                .OrderBy(s => s.SequenceNumber)
                .Select(s => new
                {
                    s.PortId,
                    PortName = s.Port.Name,
                    s.SequenceNumber
                }),

            Movements = trip.MovementRegistrations
                .OrderBy(m => m.DateTime)
                .Select(m => new
                {
                    m.Id,
                    PortName = m.Port.Name,
                    EventType = m.EventType.ToString(),
                    m.DateTime,
                    m.Comment
                })
        });
    }

    // Создание рейса
    [HttpPost]
    [Authorize(Policy = "DispatcherOnly")]
    public async Task<IActionResult> Create(CreateTripDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Number))
            return BadRequest(new { message = "Укажите номер рейса." });

        if (dto.ShipId <= 0 || dto.RouteId <= 0)
            return BadRequest(new { message = "Укажите корректные судно и маршрут." });
        
        if (dto.DepartureDateTime < DateTime.UtcNow)
        {
            return BadRequest(new
            {
                message = "Нельзя назначить отправление на прошедшую дату и время."
            });
        }

        if (dto.DepartureDateTime >= dto.PlannedArrivalDateTime)
            return BadRequest(new
            {
                message = "Планируемое прибытие должно быть позже отправления."
            });

        if (!Enum.IsDefined(dto.TripType))
            return BadRequest(new { message = "Указан неизвестный тип рейса." });

        var number = dto.Number.Trim();

        if (await _context.Trips.AnyAsync(t => t.Number == number))
            return Conflict(new { message = "Рейс с таким номером уже существует." });

        var ship = await _context.Ships.FindAsync(dto.ShipId);

        if (ship == null)
            return BadRequest(new { message = "Судно не найдено." });

        if (ship.ShipStatus != ShipStatus.Available)
            return BadRequest(new { message = "Судно недоступно для назначения." });

        var route = await _context.Routes
            .Include(r => r.Stops)
            .FirstOrDefaultAsync(r => r.Id == dto.RouteId);

        if (route == null)
            return BadRequest(new { message = "Маршрут не найден." });

        if (route.Stops.Count < 2)
            return BadRequest(new
            {
                message = "Для рейса маршрут должен содержать минимум две остановки."
            });

        if (dto.CaptainId.HasValue)
        {
            var captain = await _context.Users.FirstOrDefaultAsync(u =>
                u.Id == dto.CaptainId.Value &&
                u.Role == UserRole.Captain &&
                u.IsActive);

            if (captain == null)
                return BadRequest(new { message = "Действующий капитан не найден." });
        }

        var trip = new Trip
        {
            Number = number,
            ShipId = dto.ShipId,
            RouteId = dto.RouteId,
            CaptainId = dto.CaptainId,
            DepartureDateTime = dto.DepartureDateTime,
            PlannedArrivalDateTime = dto.PlannedArrivalDateTime,
            TripType = dto.TripType,
            Status = TripStatus.Planned
        };

        ship.ShipStatus = ShipStatus.Assigned;

        await _context.Trips.AddAsync(trip);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = trip.Id }, new
        {
            trip.Id,
            trip.Number,
            Status = trip.Status.ToString(),
            message = "Рейс создан."
        });
    }

    // Изменение плановых данных рейса
    [HttpPut("{id:int}")]
    [Authorize(Policy = "DispatcherOnly")]
    public async Task<IActionResult> Update(int id, UpdateTripDto dto)
    {
        var trip = await _context.Trips
            .Include(t => t.Ship)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (trip == null)
            return NotFound(new { message = "Рейс не найден." });

        if (trip.Status != TripStatus.Planned)
            return BadRequest(new
            {
                message = "Изменять параметры можно только у запланированного рейса."
            });

        if (string.IsNullOrWhiteSpace(dto.Number))
            return BadRequest(new { message = "Укажите номер рейса." });

        if (dto.DepartureDateTime < DateTime.UtcNow)
        {
            return BadRequest(new
            {
                message = "Нельзя назначить отправление на прошедшую дату и время."
            });
        }

        if (dto.DepartureDateTime >= dto.PlannedArrivalDateTime)
            return BadRequest(new
            {
                message = "Планируемое прибытие должно быть позже отправления."
            });

        if (!Enum.IsDefined(dto.TripType))
            return BadRequest(new { message = "Указан неизвестный тип рейса." });

        var number = dto.Number.Trim();

        if (await _context.Trips.AnyAsync(t =>
                t.Id != id && t.Number == number))
            return Conflict(new { message = "Такой номер рейса уже используется." });

        var newShip = await _context.Ships.FindAsync(dto.ShipId);

        if (newShip == null)
            return BadRequest(new { message = "Судно не найдено." });

        if (dto.ShipId != trip.ShipId &&
            newShip.ShipStatus != ShipStatus.Available)
            return BadRequest(new { message = "Новое судно недоступно." });

        var routeExists = await _context.Routes
            .AnyAsync(r => r.Id == dto.RouteId && r.Stops.Count >= 2);

        if (!routeExists)
            return BadRequest(new
            {
                message = "Маршрут не найден или содержит меньше двух остановок."
            });

        if (dto.ShipId != trip.ShipId)
        {
            trip.Ship.ShipStatus = ShipStatus.Available;
            newShip.ShipStatus = ShipStatus.Assigned;
        }

        trip.Number = number;
        trip.ShipId = dto.ShipId;
        trip.RouteId = dto.RouteId;
        trip.DepartureDateTime = dto.DepartureDateTime;
        trip.PlannedArrivalDateTime = dto.PlannedArrivalDateTime;
        trip.TripType = dto.TripType;

        await _context.SaveChangesAsync();

        return Ok(new { message = "Данные рейса обновлены." });
    }

    // Назначение капитана
    [HttpPut("{id:int}/captain")]
    [Authorize(Policy = "DispatcherOnly")]
    public async Task<IActionResult> AssignCaptain(
        int id,
        AssignCaptainDto dto)
    {
        var trip = await _context.Trips.FindAsync(id);

        if (trip == null)
            return NotFound(new { message = "Рейс не найден." });

        if (trip.Status != TripStatus.Planned &&
            trip.Status != TripStatus.Loading)
            return BadRequest(new
            {
                message = "Нельзя менять капитана после подготовки рейса."
            });

        var captain = await _context.Users.FirstOrDefaultAsync(u =>
            u.Id == dto.CaptainId &&
            u.Role == UserRole.Captain &&
            u.IsActive);

        if (captain == null)
            return BadRequest(new { message = "Действующий капитан не найден." });

        trip.CaptainId = captain.Id;

        await _context.SaveChangesAsync();

        return Ok(new { message = "Капитан назначен." });
    }

    // Начало подготовки рейса
    [HttpPost("{id:int}/loading")]
    [Authorize(Policy = "DispatcherOnly")]
    public async Task<IActionResult> StartLoading(int id)
    {
        var trip = await _context.Trips.FindAsync(id);

        if (trip == null)
            return NotFound(new { message = "Рейс не найден." });

        if (trip.Status != TripStatus.Planned)
            return BadRequest(new { message = "Рейс уже не находится в статусе Planned." });

        trip.Status = TripStatus.Loading;

        await _context.SaveChangesAsync();

        return Ok(new { message = "Подготовка рейса начата." });
    }

    // Подтверждение готовности рейса
    [HttpPost("{id:int}/ready")]
    [Authorize(Policy = "DispatcherOnly")]
    public async Task<IActionResult> MarkReady(int id)
    {
        var trip = await _context.Trips
            .Include(t => t.Ship)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (trip == null)
            return NotFound(new { message = "Рейс не найден." });

        if (trip.Status != TripStatus.Loading)
            return BadRequest(new { message = "Рейс должен находиться в статусе Loading." });

        if (!trip.CaptainId.HasValue)
            return BadRequest(new { message = "Сначала назначьте капитана." });

        var teamExists = await _context.ShipTeams
            .AnyAsync(t => t.ShipId == trip.ShipId &&
                           t.EndDate == null &&
                           t.CrewMembers.Any());

        if (!teamExists)
            return BadRequest(new { message = "У судна нет действующей команды." });

        trip.Status = TripStatus.Ready;

        await _context.SaveChangesAsync();

        return Ok(new { message = "Рейс готов к отправлению." });
    }

    // Отправление судна
    [HttpPost("{id:int}/departure")]
    [Authorize(Policy = "CaptainOnly")]
    public async Task<IActionResult> RegisterDeparture(int id)
    {
        var trip = await _context.Trips
            .Include(t => t.Route)
                .ThenInclude(r => r.Stops)
            .Include(t => t.Ship)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (trip == null)
            return NotFound(new { message = "Рейс не найден." });

        if (trip.CaptainId != GetCurrentUserId())
            return Forbid();

        if (trip.Status != TripStatus.Ready)
            return BadRequest(new
            {
                message = "Рейс не готов к отправлению. Для задержанного рейса сначала необходимо устранить причину задержки."
            });

        var alreadyDeparted = await _context.MovementRegistrations
            .AnyAsync(m => m.TripId == id &&
                           m.EventType == MovementEventType.Departure);

        if (alreadyDeparted)
            return BadRequest(new { message = "Отправление уже зарегистрировано." });

        var firstStop = trip.Route.Stops
            .OrderBy(s => s.SequenceNumber)
            .FirstOrDefault();

        if (firstStop == null)
            return BadRequest(new { message = "В маршруте отсутствуют остановки." });

        var now = DateTime.UtcNow;

        var movement = new MovementRegistration
        {
            TripId = trip.Id,
            PortId = firstStop.PortId,
            EventType = MovementEventType.Departure,
            DateTime = now,
            Comment = "Отправление судна."
        };

        trip.Status = TripStatus.InProgress;
        trip.Ship.ShipStatus = ShipStatus.InTrip;

        await _context.MovementRegistrations.AddAsync(movement);
        await _context.SaveChangesAsync();

        return Ok(new { message = "Отправление зарегистрировано.", dateTime = now });
    }

    // Прибытие судна
    [HttpPost("{id:int}/arrival")]
    [Authorize(Policy = "CaptainOnly")]
    public async Task<IActionResult> RegisterArrival(int id)
    {
        var trip = await _context.Trips
            .Include(t => t.Route)
                .ThenInclude(r => r.Stops)
            .Include(t => t.Ship)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (trip == null)
            return NotFound(new { message = "Рейс не найден." });

        if (trip.CaptainId != GetCurrentUserId())
            return Forbid();

        if (trip.Status != TripStatus.InProgress &&
            trip.Status != TripStatus.Delayed)
            return BadRequest(new { message = "Нельзя зарегистрировать прибытие для этого статуса рейса." });

        var alreadyArrived = await _context.MovementRegistrations
            .AnyAsync(m => m.TripId == id &&
                           m.EventType == MovementEventType.Arrival);

        if (alreadyArrived)
            return BadRequest(new { message = "Прибытие уже зарегистрировано." });

        var departureExists = await _context.MovementRegistrations
            .AnyAsync(m => m.TripId == id &&
                           m.EventType == MovementEventType.Departure);

        if (!departureExists)
            return BadRequest(new { message = "Сначала необходимо зарегистрировать отправление." });

        var lastStop = trip.Route.Stops
            .OrderByDescending(s => s.SequenceNumber)
            .FirstOrDefault();

        if (lastStop == null)
            return BadRequest(new { message = "В маршруте отсутствуют остановки." });

        var now = DateTime.UtcNow;

        var movement = new MovementRegistration
        {
            TripId = trip.Id,
            PortId = lastStop.PortId,
            EventType = MovementEventType.Arrival,
            DateTime = now,
            Comment = "Прибытие судна."
        };

        trip.ActualArrivalDateTime = now;
        trip.Status = TripStatus.Completed;
        trip.Ship.ShipStatus = ShipStatus.Available;

        await _context.MovementRegistrations.AddAsync(movement);
        await _context.SaveChangesAsync();

        return Ok(new { message = "Прибытие зарегистрировано. Рейс завершён.", dateTime = now });
    }

    // Регистрация задержки
    [HttpPost("{id:int}/delay")]
    [Authorize]
    public async Task<IActionResult> DelayTrip(int id, DelayTripDto dto)
    {
        var trip = await _context.Trips
            .FirstOrDefaultAsync(t => t.Id == id);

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

        if (trip.Status != TripStatus.Ready &&
            trip.Status != TripStatus.InProgress)
        {
            return BadRequest(new
            {
                message = "Задержать можно только подготовленный или выполняющийся рейс."
            });
        }

        // Переводим рейс в статус задержанного.
        trip.Status = TripStatus.Delayed;

        // Автоматически регистрируем происшествие.
        var incident = new Incident
        {
            TripId = trip.Id,
            Type = IncidentType.Delay,
            Description = string.IsNullOrWhiteSpace(dto.Comment)
                ? "Причина задержки не указана."
                : dto.Comment.Trim(),
            DateTime = DateTime.UtcNow,
            Status = IncidentStatus.Open
        };

        _context.Incidents.Add(incident);

        await _context.SaveChangesAsync();

        return Ok(new
        {
            message = "Рейс отмечен как задержанный. Происшествие зарегистрировано.",
            tripId = trip.Id,
            incidentId = incident.Id,
            status = trip.Status.ToString()
        });
    }
    

    // Отмена рейса
    [HttpPost("{id:int}/cancel")]
    [Authorize(Policy = "DispatcherOnly")]
    public async Task<IActionResult> CancelTrip(int id)
    {
        var trip = await _context.Trips
            .Include(t => t.Ship)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (trip == null)
            return NotFound(new { message = "Рейс не найден." });

        if (trip.Status != TripStatus.Planned &&
            trip.Status != TripStatus.Loading &&
            trip.Status != TripStatus.Ready &&
            trip.Status != TripStatus.Delayed)
            return BadRequest(new { message = "Нельзя отменить рейс в текущем статусе." });

        var departureExists = await _context.MovementRegistrations
            .AnyAsync(m => m.TripId == id &&
                           m.EventType == MovementEventType.Departure);

        if (departureExists)
            return BadRequest(new { message = "Уже отправленный рейс нельзя отменить." });

        trip.Status = TripStatus.Cancelled;
        trip.Ship.ShipStatus = ShipStatus.Available;

        await _context.SaveChangesAsync();

        return Ok(new { message = "Рейс отменён." });
    }

    private int? GetCurrentUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier);

        return int.TryParse(value, out var id) ? id : null;
    }
}
