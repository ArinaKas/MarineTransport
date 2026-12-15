namespace MarineTransport.Notifications.Abstractions;

public interface IVoyageNotificationService
{
    string CreateDepartureNotification(
        string voyageNumber,
        string shipName,
        string portName,
        DateTime departureDate
    );

    string CreateArrivalNotification(
        string voyageNumber,
        string shipName,
        string portName,
        DateTime arrivalDate
    );
}
