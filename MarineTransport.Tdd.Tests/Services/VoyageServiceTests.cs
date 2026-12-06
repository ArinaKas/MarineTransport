using MarineTransport.Tdd.Models;
using MarineTransport.Tdd.Services;

namespace MarineTransport.Tdd.Tests.Services;

public class VoyageServiceTests
{
    [Test]
    public void RegisterDeparture_ShouldChangeVoyageStatusAndAddMovementRegistration()
    {
        // Arrange — подготовка тестовых данных

        var departurePort = new Port
        {
            Id = 1,
            Name = "Порт Роттердам",
            City = "Роттердам",
            Country = "Нидерланды"
        };

        var arrivalPort = new Port
        {
            Id = 2,
            Name = "Порт Хельсинки",
            City = "Хельсинки",
            Country = "Финляндия"
        };

        var voyage = new Voyage
        {
            Id = 1,
            Number = "TR-001",
            Ship = new Ship
            {
                Id = 1,
                Name = "Baltic Star"
            },
            Route = new Route
            {
                Id = 1,
                Name = "Роттердам — Хельсинки",
                DeparturePort = departurePort,
                ArrivalPort = arrivalPort
            },

            Crew = new List<CrewMember>
            {
                new CrewMember
                {
                    Id = 1,
                    FullName = "Воробьёв Джек Капитанович",
                    Position = "Капитан",
                    Qualification = "Капитан дальнего плавания",
                    IsAvailable = false
                }
            }
        };

        var departureDate = new DateTime(2026, 12, 6, 10, 30, 0);

        var service = new VoyageService();

        // Act — выполнение проверяемого действия

        service.RegisterDeparture(voyage, departureDate);

        // Assert — проверка результата

        Assert.That(voyage.Status, Is.EqualTo(VoyageStatus.InProgress));

        Assert.That(voyage.MovementRegistrations, Has.Count.EqualTo(1));

        var registration = voyage.MovementRegistrations[0];

        Assert.That(registration.EventType, Is.EqualTo(MovementEventType.Departure));
        Assert.That(registration.Port, Is.EqualTo(departurePort));
        Assert.That(registration.EventDate, Is.EqualTo(departureDate));
    }

    
    [Test]
    public void RegisterArrival_ShouldCompleteVoyageAndAddMovementRegistration()
    {
        // Arrange — подготовка тестовых данных

        var departurePort = new Port
        {
            Id = 1,
            Name = "Порт Роттердам",
            City = "Роттердам",
            Country = "Нидерланды"
        };

        var arrivalPort = new Port
        {
            Id = 2,
            Name = "Порт Хельсинки",
            City = "Хельсинки",
            Country = "Финляндия"
        };

        var voyage = new Voyage
        {
            Id = 1,
            Number = "TR-001",
            Ship = new Ship
            {
                Id = 1,
                Name = "Baltic Star"
            },
            Route = new Route
            {
                Id = 1,
                Name = "Роттердам — Хельсинки",
                DeparturePort = departurePort,
                ArrivalPort = arrivalPort
            },
            Status = VoyageStatus.InProgress
        };

        var arrivalDate = new DateTime(2026, 12, 8, 15, 45, 0);

        var service = new VoyageService();

        // Act — регистрация прибытия

        service.RegisterArrival(voyage, arrivalDate);

        // Assert — проверка результата

        Assert.That(voyage.Status, Is.EqualTo(VoyageStatus.Completed));

        Assert.That(voyage.MovementRegistrations, Has.Count.EqualTo(1));

        var registration = voyage.MovementRegistrations[0];

        Assert.That(registration.EventType, Is.EqualTo(MovementEventType.Arrival));
        Assert.That(registration.Port, Is.EqualTo(arrivalPort));
        Assert.That(registration.EventDate, Is.EqualTo(arrivalDate));
    }

    [Test]
    public void AssignCrewMember_ShouldAddCrewMemberToVoyageAndMarkAsUnavailable()
    {
        var voyage = new Voyage
        {
            Id = 1,
            Number = "TR-001",
            Ship = new Ship
            {
                Id = 1,
                Name = "Baltic Star"
            }
        };

        var crewMember = new CrewMember
        {
            Id = 1,
            FullName = "Однооков Адмирал Нельсонович",
            Position = "Капитан",
            Qualification = "Капитан дальнего плавания",
            IsAvailable = true
        };

        var service = new VoyageService();

        service.AssignCrewMember(voyage, crewMember);

        Assert.That(voyage.Crew, Does.Contain(crewMember));
        Assert.That(crewMember.IsAvailable, Is.False);
    }

    [Test]
    public void CreateRoute_ShouldCreateRouteWithDepartureAndArrivalPorts()
    {
        var departurePort = new Port
        {
            Id = 1,
            Name = "Порт Роттердам",
            City = "Роттердам",
            Country = "Нидерланды"
        };

        var arrivalPort = new Port
        {
            Id = 2,
            Name = "Порт Хельсинки",
            City = "Хельсинки",
            Country = "Финляндия"
        };

        var service = new VoyageService();

        var route = service.CreateRoute(
            "Роттердам — Хельсинки",
            departurePort,
            arrivalPort
        );

        Assert.That(route, Is.Not.Null);
        Assert.That(route.Name, Is.EqualTo("Роттердам — Хельсинки"));
        Assert.That(route.DeparturePort, Is.EqualTo(departurePort));
        Assert.That(route.ArrivalPort, Is.EqualTo(arrivalPort));
    }

    [Test]
    public void RegisterDeparture_WithoutCrew_ShouldThrowException()
    {
        var departurePort = new Port
        {
            Id = 1,
            Name = "Порт Роттердам",
            City = "Роттердам",
            Country = "Нидерланды"
        };

        var arrivalPort = new Port
        {
            Id = 2,
            Name = "Порт Хельсинки",
            City = "Хельсинки",
            Country = "Финляндия"
        };

        var voyage = new Voyage
        {
            Id = 1,
            Number = "TR-002",
            Ship = new Ship
            {
                Id = 1,
                Name = "Baltic Star"
            },
            Route = new Route
            {
                Id = 1,
                Name = "Роттердам — Хельсинки",
                DeparturePort = departurePort,
                ArrivalPort = arrivalPort
            }
        };

        var service = new VoyageService();

        Assert.Throws<InvalidOperationException>(() =>
            service.RegisterDeparture(
                voyage,
                new DateTime(2026, 12, 9, 10, 0, 0)
            )
        );

        Assert.That(voyage.Status, Is.EqualTo(VoyageStatus.Planned));
        Assert.That(voyage.MovementRegistrations, Is.Empty);
    }

}


