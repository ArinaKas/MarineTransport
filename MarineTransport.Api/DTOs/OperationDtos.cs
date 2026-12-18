using MarineTransport.Api.Enums;

namespace MarineTransport.Api.DTOs;

public class CreateCargoOperationDto
{
    public int TripId { get; set; }
    public string CargoName { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal TotalWeightTons { get; set; }
    public string Unit { get; set; } = string.Empty;
    public CargoOperationType OperationType { get; set; }
}

public class CreatePassengerOperationDto
{
    public int TripId { get; set; }
    public int PassengerCount { get; set; }
    public PassengerOperationType OperationType { get; set; }
}
