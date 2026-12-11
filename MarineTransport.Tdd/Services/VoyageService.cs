
using MarineTransport.Tdd.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

using log4net;

namespace MarineTransport.Tdd.Services;

public class VoyageService
{
    // Логгер для регистрации операций информационной системы.
    private static readonly ILog Log =
        LogManager.GetLogger(typeof(VoyageService));

    private readonly ILogger<VoyageService> _logger;

    public VoyageService(ILogger<VoyageService>? logger = null)
    {
        _logger = logger ?? NullLogger<VoyageService>.Instance;
    }

    public void RegisterDeparture(Voyage voyage, DateTime departureDate)
    {
        ValidateVoyage(voyage);

        ValidateCrewForDeparture(voyage);

        voyage.Status = VoyageStatus.InProgress;

        var registration = CreateMovementRegistration(
            voyage,
            MovementEventType.Departure,
            voyage.Route.DeparturePort,
            departureDate
        );

        voyage.MovementRegistrations.Add(registration);

        Log.Info(
            $"Зарегистрировано отправление рейса '{voyage.Number}'. " +
            $"Порт: {voyage.Route.DeparturePort.Name}. " +
            $"Дата и время: {departureDate:dd.MM.yyyy HH:mm:ss}."
        );

        _logger.LogInformation(
            "Зарегистрировано отправление рейса {VoyageNumber} из порта {PortName} в {DepartureDate}.",
            voyage.Number,
            voyage.Route.DeparturePort.Name,
            departureDate
        );
    }


    public void RegisterArrival(Voyage voyage, DateTime arrivalDate)
    {
        ValidateVoyage(voyage);

        voyage.Status = VoyageStatus.Completed;

        var registration = CreateMovementRegistration(
            voyage,
            MovementEventType.Arrival,
            voyage.Route.ArrivalPort,
            arrivalDate
        );

        voyage.MovementRegistrations.Add(registration);

        Log.Info(
            $"Зарегистрировано прибытие рейса '{voyage.Number}'. " +
            $"Порт: {voyage.Route.ArrivalPort.Name}. " +
            $"Дата и время: {arrivalDate:dd.MM.yyyy HH:mm:ss}."
        );

        _logger.LogInformation(
            "Зарегистрировано прибытие рейса {VoyageNumber} в порт {PortName} в {ArrivalDate}.",
            voyage.Number,
            voyage.Route.ArrivalPort.Name,
            arrivalDate
        );

    }

    public void AssignCrewMember(Voyage voyage, CrewMember crewMember)
    {
        ValidateVoyage(voyage);
        ValidateCrewMember(crewMember);

        voyage.Crew.Add(crewMember);
        crewMember.IsAvailable = false;

        Log.Info(
            $"Член экипажа '{crewMember.FullName}' " +
            $"назначен на рейс '{voyage.Number}'."
        );

        _logger.LogInformation(
            "Член экипажа {CrewMemberName} назначен на рейс {VoyageNumber}.",
            crewMember.FullName,
            voyage.Number
        );

    }


    private static MovementRegistration CreateMovementRegistration(
        Voyage voyage,
        MovementEventType eventType,
        Port port,
        DateTime eventDate)
    {
        return new MovementRegistration
        {
            Id = voyage.MovementRegistrations.Count + 1,
            EventType = eventType,
            Port = port,
            EventDate = eventDate
        };
    }

    private static void ValidateVoyage(Voyage voyage)
    {
        if (voyage == null)
        {
            throw new ArgumentNullException(nameof(voyage));
        }
    }

    private static void ValidateCrewMember(CrewMember crewMember)
    {
        if (crewMember == null)
        {
            throw new ArgumentNullException(nameof(crewMember));
        }

        if (!crewMember.IsAvailable)
        {
            throw new InvalidOperationException(
                "Член экипажа уже назначен на другой рейс."
            );
        }
    }

    public Route CreateRoute(
        string name,
        Port departurePort,
        Port arrivalPort)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException(
                "Название маршрута не может быть пустым.",
                nameof(name)
            );
        }

        ValidateRoutePorts(departurePort, arrivalPort);

        var route = new Route
        {
            Name = name,
            DeparturePort = departurePort,
            ArrivalPort = arrivalPort
        };

        _logger.LogInformation(
            "Создан маршрут {RouteName}: {DeparturePort} — {ArrivalPort}.",
            route.Name,
            departurePort.Name,
            arrivalPort.Name
        );

        Log.Info(
            $"Создан маршрут '{route.Name}'. " +
            $"Порт отправления: {route.DeparturePort.Name}. " +
            $"Порт прибытия: {route.ArrivalPort.Name}."
        );

        return route;
    }

    private static void ValidateRoutePorts(
        Port departurePort,
        Port arrivalPort)
    {
        if (departurePort == null)
        {
            throw new ArgumentNullException(nameof(departurePort));
        }

        if (arrivalPort == null)
        {
            throw new ArgumentNullException(nameof(arrivalPort));
        }

        if (departurePort.Id == arrivalPort.Id)
        {
            throw new ArgumentException(
                "Порты отправления и прибытия должны отличаться."
            );
        }
    }

    private void ValidateCrewForDeparture(Voyage voyage)
    {
        if (voyage.Crew.Count == 0)
        {
            _logger.LogWarning(
            "Попытка отправить рейс {VoyageNumber} без назначенного экипажа.",
            voyage.Number
        );
            throw new InvalidOperationException(
                "Невозможно отправить судно без назначенного экипажа."
            );

            Log.Warn(
                $"Попытка отправления рейса '{voyage.Number}' " +
                "без назначенного экипажа."
            );
        }
    }

}
