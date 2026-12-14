using MarineTransport.Tdd.Models;

using log4net;

namespace MarineTransport.Tdd.Services;

public class VoyageService : IVoyageService
{
    // Логгер для регистрации операций информационной системы.
    private static readonly ILog Log =
        LogManager.GetLogger(typeof(VoyageService));

    public void RegisterDeparture(Voyage voyage, DateTime departureDate)
    {
        ValidateVoyage(voyage);

        try
        {
            ValidateCrewForDeparture(voyage);
        }
        catch (InvalidOperationException ex)
        {
            Log.Warn(
                $"Попытка отправления рейса '{voyage.Number}' " +
                "без назначенного экипажа.",
                ex
            );

            throw;
        }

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
            $"Зарегистрировано прибытие рейса '{voyage.Number}' " +
            $"в порт {voyage.Route.ArrivalPort.Name}. " +
            $"Дата и время: {arrivalDate:dd.MM.yyyy HH:mm:ss}."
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
            throw new InvalidOperationException(
                "Невозможно отправить судно без назначенного экипажа."
            );
        }
    }

}
