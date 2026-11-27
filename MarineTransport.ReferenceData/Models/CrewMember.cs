namespace MarineTransport.ReferenceData.Models;

public class CrewMember
{
    public int Id { get; set; }

    public string FullName { get; set; } = string.Empty;

    public string Position { get; set; } = string.Empty;

    public string Citizenship { get; set; } = string.Empty;

    public int ExperienceYears { get; set; }

    public int? ShipId { get; set; }
}