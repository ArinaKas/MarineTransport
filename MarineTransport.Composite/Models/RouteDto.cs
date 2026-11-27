namespace MarineTransport.Composite.Models;

public class RouteDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int DeparturePortId { get; set; }
    public int ArrivalPortId { get; set; }
    public double Distance { get; set; }
    public int EstimatedDurationHours { get; set; }
}
