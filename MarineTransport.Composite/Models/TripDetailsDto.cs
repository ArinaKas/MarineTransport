namespace MarineTransport.Composite.Models;

public class TripDetailsDto
{
    public int Id { get; set; }
    public string TripNumber { get; set; } = string.Empty;
    public DateTime DepartureDate { get; set; }
    public DateTime? ArrivalDate { get; set; }
    public string Status { get; set; } = string.Empty;

    public string RouteName { get; set; } = string.Empty;
    public double Distance { get; set; }
    public int EstimatedDurationHours { get; set; }

    public string ShipName { get; set; } = string.Empty;
    public string ShipType { get; set; } = string.Empty;
    public string ShipFlag { get; set; } = string.Empty;

    public string DeparturePort { get; set; } = string.Empty;
    public string ArrivalPort { get; set; } = string.Empty;
}
