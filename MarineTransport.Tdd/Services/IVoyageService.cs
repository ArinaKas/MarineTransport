using MarineTransport.Tdd.Models;

namespace MarineTransport.Tdd.Services;

public interface IVoyageService
{
    Route CreateRoute(
        string name,
        Port departurePort,
        Port arrivalPort
    );

    void AssignCrewMember(
        Voyage voyage,
        CrewMember crewMember
    );

    void RegisterDeparture(
        Voyage voyage,
        DateTime departureDate
    );

    void RegisterArrival(
        Voyage voyage,
        DateTime arrivalDate
    );
}
