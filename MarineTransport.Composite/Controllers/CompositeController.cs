using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Json;
using MarineTransport.Composite.Models;

namespace MarineTransport.Composite.Controllers;

[ApiController]
[Route("api/composite")]
public class CompositeController : ControllerBase
{
    private readonly IHttpClientFactory _httpClientFactory;

    public CompositeController(IHttpClientFactory httpClientFactory)
    {
        _httpClientFactory = httpClientFactory;
    }

    // Получение полной информации о рейсе
    [HttpGet("trips/{id}")]
    public async Task<ActionResult<TripDetailsDto>> GetTripDetails(int id)
    {
        try
        {
            // Получаем рейс из Voyages
            var voyagesClient =
                _httpClientFactory.CreateClient("Voyages");

            var trip = await voyagesClient.GetFromJsonAsync<TripDto>(
                $"api/trips/{id}");

            if (trip == null)
            {
                return NotFound("Рейс не найден.");
            }

            // Получаем маршрут из Voyages
            var route = await voyagesClient.GetFromJsonAsync<RouteDto>(
                $"api/routes/{trip.RouteId}");

            if (route == null)
            {
                return StatusCode(502, "Не удалось получить маршрут.");
            }

            // Получаем данные из ReferenceData
            var referenceClient =
                _httpClientFactory.CreateClient("ReferenceData");

            var ship = await referenceClient.GetFromJsonAsync<ShipDto>(
                $"api/ships/{trip.ShipId}");

            var departurePort =
                await referenceClient.GetFromJsonAsync<PortDto>(
                    $"api/ports/{route.DeparturePortId}");

            var arrivalPort =
                await referenceClient.GetFromJsonAsync<PortDto>(
                    $"api/ports/{route.ArrivalPortId}");

            if (ship == null || departurePort == null || arrivalPort == null)
            {
                return StatusCode(
                    502,
                    "Не удалось получить данные о судне или портах.");
            }

            // Объединяем полученные данные
            var result = new TripDetailsDto
            {
                Id = trip.Id,
                TripNumber = trip.TripNumber,
                DepartureDate = trip.DepartureDate,
                ArrivalDate = trip.ArrivalDate,
                Status = trip.Status,

                RouteName = route.Name,
                Distance = route.Distance,
                EstimatedDurationHours = route.EstimatedDurationHours,

                ShipName = ship.Name,
                ShipType = ship.Type,
                ShipFlag = ship.Flag,

                DeparturePort = departurePort.Name + ", " +
                                 departurePort.City,

                ArrivalPort = arrivalPort.Name + ", " +
                              arrivalPort.City
            };

            return Ok(result);
        }
        catch (HttpRequestException)
        {
            return StatusCode(
                503,
                "Один из микросервисов недоступен.");
        }
    }
}
