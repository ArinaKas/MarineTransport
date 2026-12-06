namespace MarineTransport.Tdd.Models;

public class Ship
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string RegistrationNumber { get; set; } = string.Empty;

    public string Type { get; set; } = string.Empty;

    public double Capacity { get; set; }
}
