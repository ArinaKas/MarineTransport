namespace MarineTransport.Tdd.Models;

public class MovementRegistration
{
    public int Id { get; set; }

    public MovementEventType EventType { get; set; }

    public Port Port { get; set; } = new();

    public DateTime EventDate { get; set; }
}
