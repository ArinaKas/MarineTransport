namespace MarineTransport.ReferenceData.Models;

public class Ship
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string IMO { get; set; } = string.Empty;

    public string Type { get; set; } = string.Empty;

    public string Flag { get; set; } = string.Empty;

    public int YearBuilt { get; set; }

    public double DeadweightTonnage { get; set; }

    public string Status { get; set; } = string.Empty;
}