namespace MarineTransport.Voyages.Models;

public class Trip
{
    public int Id { get; set; }

    public string TripNumber { get; set; } = string.Empty;

    public int RouteId { get; set; }

    public int ShipId { get; set; }

    public DateTime DepartureDate { get; set; }

    public DateTime? ArrivalDate { get; set; }

    public string Status { get; set; } = string.Empty;
}