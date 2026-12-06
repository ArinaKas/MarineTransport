namespace MarineTransport.Tdd.Models;

public class Voyage
{
    public int Id { get; set; }

    public string Number { get; set; } = string.Empty;

    public Ship Ship { get; set; } = new();

    public Route Route { get; set; } = new();

    public VoyageStatus Status { get; set; } = VoyageStatus.Planned;

    public List<CrewMember> Crew { get; set; } = new();

    public List<MovementRegistration> MovementRegistrations
        { get; set; } = new();
}
