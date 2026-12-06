namespace MarineTransport.Tdd.Models;

public class Route
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public Port DeparturePort { get; set; } = new();

    public Port ArrivalPort { get; set; } = new();
}
