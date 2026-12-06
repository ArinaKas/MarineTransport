namespace MarineTransport.Tdd.Models;

public class CrewMember
{
    public int Id { get; set; }

    public string FullName { get; set; } = string.Empty;

    public string Position { get; set; } = string.Empty;

    public string Qualification { get; set; } = string.Empty;

    public bool IsAvailable { get; set; } = true;
}
