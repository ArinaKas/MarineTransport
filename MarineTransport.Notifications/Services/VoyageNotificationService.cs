using MarineTransport.Notifications.Abstractions;

namespace MarineTransport.Notifications.Services;

public class VoyageNotificationService : IVoyageNotificationService
{
    public string CreateDepartureNotification(
        string voyageNumber,
        string shipName,
        string portName,
        DateTime departureDate)
    {
        return
            $"Уведомление: судно '{shipName}' " +
            $"отправилось в рейс {voyageNumber} " +
            $"из порта {portName}. " +
            $"Дата и время: {departureDate:dd.MM.yyyy HH:mm:ss}.";
    }

    public string CreateArrivalNotification(
        string voyageNumber,
        string shipName,
        string portName,
        DateTime arrivalDate)
    {
        return
            $"Уведомление: судно '{shipName}' " +
            $"завершило рейс {voyageNumber} " +
            $"и прибыло в порт {portName}. " +
            $"Дата и время: {arrivalDate:dd.MM.yyyy HH:mm:ss}.";
    }
}
