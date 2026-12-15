using System.Text.Json;
using MarineTransport.Api.Data;
using MarineTransport.Api.DTOs;
using MarineTransport.Api.Enums;
using MarineTransport.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MarineTransport.Api.Controllers;

[ApiController]
[Route("api/reports")]
[Authorize(Policy = "DispatcherOnly")]
public class ReportsController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public ReportsController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var reports = await _context.TransportReports
            .OrderByDescending(r => r.GeneratedAt)
            .Select(r => new
            {
                r.Id,
                r.PeriodStart,
                r.PeriodEnd,
                r.GeneratedAt
            })
            .ToListAsync();

        return Ok(reports);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var report = await _context.TransportReports
            .FirstOrDefaultAsync(r => r.Id == id);

        if (report == null)
            return NotFound(new { message = "Отчёт не найден." });

        var reportData = JsonSerializer.Deserialize<JsonElement>(
            report.ReportData);

        return Ok(new
        {
            report.Id,
            report.PeriodStart,
            report.PeriodEnd,
            report.GeneratedAt,
            ReportData = reportData
        });
    }

    [HttpPost("generate")]
    public async Task<IActionResult> Generate(GenerateReportDto dto)
    {
        if (dto.PeriodStart == default ||
            dto.PeriodEnd == default)
        {
            return BadRequest(new
            {
                message = "Укажите начало и конец периода."
            });
        }

        if (dto.PeriodStart > dto.PeriodEnd)
        {
            return BadRequest(new
            {
                message = "Начало периода не может быть позже его окончания."
            });
        }

        var trips = await _context.Trips
            .Where(t => t.DepartureDateTime >= dto.PeriodStart &&
                        t.DepartureDateTime <= dto.PeriodEnd)
            .ToListAsync();

        var tripIds = trips.Select(t => t.Id).ToList();

        var cargoOperations = await _context.CargoOperations
            .Where(o => tripIds.Contains(o.TripId))
            .ToListAsync();

        var passengerOperations = await _context.PassengerOperations
            .Where(o => tripIds.Contains(o.TripId))
            .ToListAsync();

        var incidents = await _context.Incidents
            .Where(i => tripIds.Contains(i.TripId))
            .ToListAsync();

        var reportData = new
        {
            Summary = new
            {
                TotalTrips = trips.Count,
                CompletedTrips = trips.Count(t =>
                    t.Status == TripStatus.Completed),
                DelayedTrips = trips.Count(t =>
                    t.Status == TripStatus.Delayed),
                CancelledTrips = trips.Count(t =>
                    t.Status == TripStatus.Cancelled),
                InterruptedTrips = trips.Count(t =>
                    t.Status == TripStatus.Interrupted)
            },

            TripsByStatus = trips
                .GroupBy(t => t.Status)
                .ToDictionary(
                    g => g.Key.ToString(),
                    g => g.Count()),

            TripsByType = trips
                .GroupBy(t => t.TripType)
                .ToDictionary(
                    g => g.Key.ToString(),
                    g => g.Count()),

            CargoStatistics = new
            {
                TotalOperations = cargoOperations.Count,
                LoadingQuantity = cargoOperations
                    .Where(o => o.OperationType == CargoOperationType.Loading)
                    .Sum(o => o.Quantity),
                UnloadingQuantity = cargoOperations
                    .Where(o => o.OperationType == CargoOperationType.Unloading)
                    .Sum(o => o.Quantity),
                OperationsByType = cargoOperations
                    .GroupBy(o => o.OperationType)
                    .ToDictionary(
                        g => g.Key.ToString(),
                        g => g.Count())
            },

            PassengerStatistics = new
            {
                TotalOperations = passengerOperations.Count,
                BoardedPassengers = passengerOperations
                    .Where(o => o.OperationType == PassengerOperationType.Boarding)
                    .Sum(o => o.PassengerCount),
                DisembarkedPassengers = passengerOperations
                    .Where(o => o.OperationType == PassengerOperationType.Disembarkation)
                    .Sum(o => o.PassengerCount),
                OperationsByType = passengerOperations
                    .GroupBy(o => o.OperationType)
                    .ToDictionary(
                        g => g.Key.ToString(),
                        g => g.Count())
            },

            IncidentStatistics = new
            {
                TotalIncidents = incidents.Count,
                OpenIncidents = incidents.Count(i =>
                    i.Status == IncidentStatus.Open),
                ResolvedIncidents = incidents.Count(i =>
                    i.Status == IncidentStatus.Resolved),
                IncidentsByType = incidents
                    .GroupBy(i => i.Type)
                    .ToDictionary(
                        g => g.Key.ToString(),
                        g => g.Count())
            }
        };

        var report = new TransportReport
        {
            PeriodStart = dto.PeriodStart,
            PeriodEnd = dto.PeriodEnd,
            GeneratedAt = DateTime.UtcNow,
            ReportData = JsonSerializer.Serialize(reportData)
        };

        _context.TransportReports.Add(report);
        await _context.SaveChangesAsync();

        return CreatedAtAction(
            nameof(GetById),
            new { id = report.Id },
            new
            {
                report.Id,
                report.PeriodStart,
                report.PeriodEnd,
                report.GeneratedAt,
                ReportData = reportData
            });
    }
}
