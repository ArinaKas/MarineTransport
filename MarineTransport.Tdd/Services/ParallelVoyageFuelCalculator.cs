using System.Collections.Concurrent;

namespace MarineTransport.Tdd.Services;

/// <summary>
/// Исходные данные для расчёта расхода топлива на рейсе.
/// </summary>
public class VoyageFuelInput
{
    public int VoyageId { get; set; }

    public string VoyageNumber { get; set; } = string.Empty;

    // Расстояние маршрута в морских милях.
    public double Distance { get; set; }

    // Базовый расход топлива судна на одну морскую милю.
    public double FuelConsumptionPerMile { get; set; }

    // Коэффициент загрузки судна.
    public double LoadCoefficient { get; set; }

    // Коэффициент погодных условий.
    public double WeatherCoefficient { get; set; }
}

/// <summary>
/// Результат расчёта расхода топлива.
/// </summary>
public class VoyageFuelResult
{
    public int VoyageId { get; set; }

    public string VoyageNumber { get; set; } = string.Empty;

    public double FuelConsumption { get; set; }
}

/// <summary>
/// Выполняет последовательный и параллельный расчёт
/// расхода топлива для морских рейсов.
/// </summary>
public class ParallelVoyageFuelCalculator
{
    /// <summary>
    /// Последовательный расчёт расхода топлива.
    /// </summary>
    public List<VoyageFuelResult> CalculateSequential(
        IReadOnlyList<VoyageFuelInput> voyages)
    {
        ValidateInput(voyages);

        var results = new List<VoyageFuelResult>(voyages.Count);

        for (int i = 0; i < voyages.Count; i++)
        {
            results.Add(CalculateFuel(voyages[i]));
        }

        return results;
    }

    /// <summary>
    /// Параллельный расчёт расхода топлива
    /// с использованием Parallel.For.
    /// </summary>
    public List<VoyageFuelResult> CalculateParallel(
        IReadOnlyList<VoyageFuelInput> voyages,
        int? maxDegreeOfParallelism = null)
    {
        ValidateInput(voyages);

        var results = new VoyageFuelResult[voyages.Count];

        var options = new ParallelOptions
        {
            MaxDegreeOfParallelism =
                maxDegreeOfParallelism ?? -1
        };

        Parallel.For(0, voyages.Count, options, i =>
        {
            results[i] = CalculateFuel(voyages[i]);
        });

        return results.ToList();
    }

    /// <summary>
    /// Общая формула расчёта расхода топлива.
    /// </summary>
    private static VoyageFuelResult CalculateFuel(
        VoyageFuelInput voyage)
    {
        double fuelConsumption =
            voyage.Distance *
            voyage.FuelConsumptionPerMile *
            voyage.LoadCoefficient *
            voyage.WeatherCoefficient;

        return new VoyageFuelResult
        {
            VoyageId = voyage.VoyageId,
            VoyageNumber = voyage.VoyageNumber,
            FuelConsumption = Math.Round(
                fuelConsumption,
                2
            )
        };
    }

    /// <summary>
    /// Проверка входных данных.
    /// </summary>
    private static void ValidateInput(
        IReadOnlyList<VoyageFuelInput> voyages)
    {
        ArgumentNullException.ThrowIfNull(voyages);

        foreach (var voyage in voyages)
        {
            if (voyage.Distance <= 0 ||
                voyage.FuelConsumptionPerMile <= 0 ||
                voyage.LoadCoefficient <= 0 ||
                voyage.WeatherCoefficient <= 0)
            {
                throw new ArgumentException(
                    "Параметры расчёта расхода топлива должны быть положительными."
                );
            }
        }
    }
}
