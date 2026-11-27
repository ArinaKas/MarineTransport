namespace MarineTransport.Voyages.Models;

public class TransportOperation
{
    public int Id { get; set; }

    public int TripId { get; set; }

    public string OperationType { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public double Quantity { get; set; }

    public string Unit { get; set; } = string.Empty;

    public DateTime OperationDate { get; set; }
}