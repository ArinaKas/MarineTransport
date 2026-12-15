using MarineTransport.Tdd.Services;
using NUnit.Framework;

namespace MarineTransport.Tdd.Tests.Services;

[TestFixture]
public class ParallelVoyageFuelCalculatorTests
{
    private ParallelVoyageFuelCalculator _calculator = null!;

    [SetUp]
    public void SetUp()
    {
        _calculator = new ParallelVoyageFuelCalculator();
    }

    // Проверяем последовательный расчёт.
    [Test]
    public void CalculateSequential_ShouldReturnCorrectFuelConsumption()
    {
        var voyages = new List<VoyageFuelInput>
        {
            new()
            {
                VoyageId = 1,
                VoyageNumber = "РЕЙС-001",
                Distance = 100,
                FuelConsumptionPerMile = 2,
                LoadCoefficient = 1.5,
                WeatherCoefficient = 1.2
            }
        };

        var results = _calculator.CalculateSequential(voyages);

        Assert.That(results, Has.Count.EqualTo(1));
        Assert.That(results[0].FuelConsumption, Is.EqualTo(360));
        Assert.That(results[0].VoyageNumber, Is.EqualTo("РЕЙС-001"));
    }

    // Проверяем параллельный расчёт.
    [Test]
    public void CalculateParallel_ShouldReturnCorrectFuelConsumption()
    {
        var voyages = new List<VoyageFuelInput>
        {
            new()
            {
                VoyageId = 1,
                VoyageNumber = "РЕЙС-001",
                Distance = 100,
                FuelConsumptionPerMile = 2,
                LoadCoefficient = 1.5,
                WeatherCoefficient = 1.2
            }
        };

        var results = _calculator.CalculateParallel(voyages);

        Assert.That(results, Has.Count.EqualTo(1));
        Assert.That(results[0].FuelConsumption, Is.EqualTo(360));
        Assert.That(results[0].VoyageNumber, Is.EqualTo("РЕЙС-001"));
    }

    // Проверяем совпадение последовательного и параллельного расчётов.
    [Test]
    public void CalculateParallel_ShouldMatchSequentialResults()
    {
        var voyages = new List<VoyageFuelInput>();

        for (int i = 0; i < 1000; i++)
        {
            voyages.Add(new VoyageFuelInput
            {
                VoyageId = i + 1,
                VoyageNumber = $"РЕЙС-{i + 1:D4}",
                Distance = 100 + i % 900,
                FuelConsumptionPerMile = 0.8 + (i % 10) * 0.05,
                LoadCoefficient = 0.7 + (i % 4) * 0.1,
                WeatherCoefficient = 1.0 + (i % 5) * 0.05
            });
        }

        var sequentialResults =
            _calculator.CalculateSequential(voyages);

        var parallelResults =
            _calculator.CalculateParallel(voyages);

        Assert.That(parallelResults, Has.Count.EqualTo(sequentialResults.Count));

        for (int i = 0; i < sequentialResults.Count; i++)
        {
            Assert.That(
                parallelResults[i].VoyageId,
                Is.EqualTo(sequentialResults[i].VoyageId)
            );

            Assert.That(
                parallelResults[i].FuelConsumption,
                Is.EqualTo(sequentialResults[i].FuelConsumption)
            );
        }
    }

    // Проверяем обработку пустого списка.
    [Test]
    public void CalculateSequential_ShouldReturnEmptyList_WhenInputIsEmpty()
    {
        var results = _calculator.CalculateSequential(
            new List<VoyageFuelInput>()
        );

        Assert.That(results, Is.Empty);
    }

    // Проверяем обработку пустого списка в параллельном режиме.
    [Test]
    public void CalculateParallel_ShouldReturnEmptyList_WhenInputIsEmpty()
    {
        var results = _calculator.CalculateParallel(
            new List<VoyageFuelInput>()
        );

        Assert.That(results, Is.Empty);
    }

    // Проверяем отклонение некорректного расстояния.
    [Test]
    public void CalculateSequential_ShouldThrowException_WhenDistanceIsInvalid()
    {
        var voyages = new List<VoyageFuelInput>
        {
            new()
            {
                VoyageId = 1,
                VoyageNumber = "РЕЙС-001",
                Distance = 0,
                FuelConsumptionPerMile = 2,
                LoadCoefficient = 1,
                WeatherCoefficient = 1
            }
        };

        Assert.Throws<ArgumentException>(
            () => _calculator.CalculateSequential(voyages)
        );
    }

    // Проверяем отклонение некорректных данных в параллельном режиме.
    [Test]
    public void CalculateParallel_ShouldThrowException_WhenDistanceIsInvalid()
    {
        var voyages = new List<VoyageFuelInput>
        {
            new()
            {
                VoyageId = 1,
                VoyageNumber = "РЕЙС-001",
                Distance = -100,
                FuelConsumptionPerMile = 2,
                LoadCoefficient = 1,
                WeatherCoefficient = 1
            }
        };

        Assert.Throws<ArgumentException>(
            () => _calculator.CalculateParallel(voyages)
        );
    }

    // Проверяем параллельный расчёт с ограничением количества потоков.
    [Test]
    public void CalculateParallel_ShouldReturnCorrectResults_WhenMaxDegreeIsLimited()
    {
        var voyages = new List<VoyageFuelInput>();

        for (int i = 0; i < 100; i++)
        {
            voyages.Add(new VoyageFuelInput
            {
                VoyageId = i + 1,
                VoyageNumber = $"РЕЙС-{i + 1:D3}",
                Distance = 200,
                FuelConsumptionPerMile = 1.5,
                LoadCoefficient = 1.2,
                WeatherCoefficient = 1.1
            });
        }

        var results = _calculator.CalculateParallel(
            voyages,
            maxDegreeOfParallelism: 2
        );

        Assert.That(results, Has.Count.EqualTo(100));

        Assert.That(
            results.All(r => r.FuelConsumption == 396),
            Is.True
        );
    }
}
