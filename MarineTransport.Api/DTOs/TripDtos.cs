using MarineTransport.Api.Enums;

namespace MarineTransport.Api.DTOs;

public class CreateTripDto
{
    public string Number { get; set; } = string.Empty;
    public int ShipId { get; set; }
    public int RouteId { get; set; }
    public int? CaptainId { get; set; }
    public DateTime DepartureDateTime { get; set; }
    public DateTime PlannedArrivalDateTime { get; set; }
    public TripType TripType { get; set; }
}

public class UpdateTripDto
{
    public string Number { get; set; } = string.Empty;
    public int ShipId { get; set; }
    public int RouteId { get; set; }
    public DateTime DepartureDateTime { get; set; }
    public DateTime PlannedArrivalDateTime { get; set; }
    public TripType TripType { get; set; }
}

public class AssignCaptainDto
{
    public int CaptainId { get; set; }
}

public class DelayTripDto
{
    public string Comment { get; set; } = string.Empty;
}
