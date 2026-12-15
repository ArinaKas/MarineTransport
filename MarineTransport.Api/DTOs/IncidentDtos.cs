using MarineTransport.Api.Enums;

namespace MarineTransport.Api.DTOs;

public class CreateIncidentDto
{
    public int TripId { get; set; }
    public IncidentType Type { get; set; }
    public string Description { get; set; } = string.Empty;
}

public class ResolveIncidentDto
{
    public string ResolutionDescription { get; set; } = string.Empty;
}
