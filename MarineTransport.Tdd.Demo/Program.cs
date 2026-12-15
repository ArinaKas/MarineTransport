using MarineTransport.Tdd.Models;
using MarineTransport.Tdd.Services;
using System.Diagnostics;

using System.Reflection;
using log4net;
using log4net.Config;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MarineTransport.Tdd.Demo.DependencyInjection;

using MarineTransport.Notifications.Abstractions;
using MarineTransport.Notifications.Services;

// Создаём папку для файлов логирования.
string logDirectory = Path.Combine(
    AppContext.BaseDirectory,
    "logs"
);

Directory.CreateDirectory(logDirectory);

// Передаём путь к папке в конфигурацию log4net.
GlobalContext.Properties["LogDirectory"] = logDirectory;

var logRepository = LogManager.GetRepository(
    Assembly.GetEntryAssembly() ?? Assembly.GetExecutingAssembly()
);

XmlConfigurator.Configure(
    logRepository,
    new FileInfo(
        Path.Combine(
            AppContext.BaseDirectory,
            "log4net.config"
        )
    )
);

// Создаём логгер демонстрационного приложения.
ILog log4netLogger = LogManager.GetLogger(
    typeof(Program)
);

// Проверяем работу log4net.
log4netLogger.Info("Запуск информационной системы Морские перевозки");

// Создаём коллекцию сервисов.
var services = new ServiceCollection();

// Регистрируем логирование.
services.AddLogging(builder =>
{
    builder.AddConsole();
    builder.SetMinimumLevel(LogLevel.Information);
});

// Регистрируем сервис рейсов.
services.AddScoped<IVoyageService, VoyageService>();

// Регистрация сервиса из внешней библиотеки.
services.AddScoped<IVoyageNotificationService, VoyageNotificationService>();

// Регистрируем демонстрационные сервисы
// с разными жизненными циклами.

services.AddTransient<TransientProbe>();

services.AddScoped<ScopedProbe>();

services.AddSingleton<SingletonProbe>();

// Регистрируем сервис с управлением ресурсами.
services.AddScoped<DisposableProbe>();


// Создаём DI-контейнер.
using var serviceProvider = services.BuildServiceProvider(
    new ServiceProviderOptions
    {
        ValidateScopes = true,
        ValidateOnBuild = true
    }
);

// Создаём область видимости.
using var scope = serviceProvider.CreateScope();

// Получаем сервис рейсов из DI-контейнера.
var voyageService = scope.ServiceProvider
    .GetRequiredService<IVoyageService>();


// Проверяем жизненный цикл Transient.
var transient1 = scope.ServiceProvider
    .GetRequiredService<TransientProbe>();

var transient2 = scope.ServiceProvider
    .GetRequiredService<TransientProbe>();

Console.WriteLine("\n=== Проверка жизненных циклов DI ===");

Console.WriteLine(
    $"Transient: {transient1.InstanceId != transient2.InstanceId}"
);


 // Проверяем автоматическое освобождение ресурсов.
Console.WriteLine("\n=== Проверка IDisposable ===");

DisposableProbe disposableProbe;

using (var disposalScope = serviceProvider.CreateScope())
{
    disposableProbe = disposalScope.ServiceProvider
        .GetRequiredService<DisposableProbe>();

    Console.WriteLine(
        $"До завершения области видимости: {disposableProbe.IsDisposed}"
    );
}

// После завершения области видимости DI автоматически вызывает Dispose().
Console.WriteLine(
    $"После завершения области видимости: {disposableProbe.IsDisposed}"
);


// Проверяем жизненный цикл Scoped.
var scoped1 = scope.ServiceProvider
    .GetRequiredService<ScopedProbe>();

var scoped2 = scope.ServiceProvider
    .GetRequiredService<ScopedProbe>();

Console.WriteLine(
    $"Scoped: {scoped1.InstanceId == scoped2.InstanceId}"
);

// Создаём вторую область видимости.
using var secondScope = serviceProvider.CreateScope();

var scoped3 = secondScope.ServiceProvider
    .GetRequiredService<ScopedProbe>();

Console.WriteLine(
    $"Scoped в разных областях: {scoped1.InstanceId != scoped3.InstanceId}"
);

// Проверяем жизненный цикл Singleton.
var singleton1 = scope.ServiceProvider
    .GetRequiredService<SingletonProbe>();

var singleton2 = secondScope.ServiceProvider
    .GetRequiredService<SingletonProbe>();

Console.WriteLine(
    $"Singleton: {singleton1.InstanceId == singleton2.InstanceId}"
);


Console.WriteLine("=== Демонстрация системы логирования ===");

// Создаём порты.
var departurePort = new Port
{
    Id = 1,
    Name = "Санкт-Петербург",
    City = "Санкт-Петербург",
    Country = "Россия"
};

var arrivalPort = new Port
{
    Id = 2,
    Name = "Калининград",
    City = "Калининград",
    Country = "Россия"
};

// Создаём судно.
var ship = new Ship
{
    Id = 1,
    Name = "Морская звезда",
    RegistrationNumber = "RU-001",
    Type = "Грузовое",
    Capacity = 5000
};

// Создаём маршрут.
var route = voyageService.CreateRoute(
    "Санкт-Петербург — Калининград",
    departurePort,
    arrivalPort
);

// Создаём рейс.
var voyage = new Voyage
{
    Id = 1,
    Number = "РЕЙС-001",
    Ship = ship,
    Route = route
};

// Проверяем попытку отправления без экипажа.
Console.WriteLine("\n1. Проверка отправления без экипажа:");

try
{
    voyageService.RegisterDeparture(
        voyage,
        DateTime.Now
    );
}
catch (InvalidOperationException ex)
{
    Console.WriteLine($"Ожидаемое исключение: {ex.Message}");
}

// Создаём члена экипажа.
var crewMember = new CrewMember
{
    Id = 1,
    FullName = "Однооков Адмирал Нельсонович",
    Position = "Капитан",
    Qualification = "Высшая",
    IsAvailable = true
};

// Назначаем члена экипажа.
Console.WriteLine("\n2. Назначение экипажа:");

voyageService.AssignCrewMember(voyage, crewMember);

// Регистрируем отправление.
Console.WriteLine("\n3. Регистрация отправления:");

voyageService.RegisterDeparture(
    voyage,
    DateTime.Now
);

// Регистрируем прибытие.
Console.WriteLine("\n4. Регистрация прибытия:");

voyageService.RegisterArrival(
    voyage,
    DateTime.Now.AddHours(5)
);


// ======================================================
// 5. Сравнение последовательного и параллельного расчёта
// ======================================================

Console.WriteLine("\n=== Сравнение последовательного и параллельного расчёта топлива ===");

// Создаём набор тестовых рейсов.
const int voyageCount = 500_000;

var fuelInputs = new List<VoyageFuelInput>(voyageCount);

for (int i = 0; i < voyageCount; i++)
{
    fuelInputs.Add(new VoyageFuelInput
    {
        VoyageId = i + 1,
        VoyageNumber = $"РЕЙС-{i + 1:D6}",
        Distance = 100 + i % 900,
        FuelConsumptionPerMile = 0.8 + (i % 10) * 0.05,
        LoadCoefficient = 0.7 + (i % 4) * 0.1,
        WeatherCoefficient = 1.0 + (i % 5) * 0.05
    });
}

Console.WriteLine($"Количество рейсов: {voyageCount:N0}");

// Создаём калькулятор.
var fuelCalculator = new ParallelVoyageFuelCalculator();

// Предварительный запуск для прогрева.
var warmupData = fuelInputs.Take(1000).ToList();

fuelCalculator.CalculateSequential(warmupData);
fuelCalculator.CalculateParallel(warmupData);

// Количество измерений.
const int measurements = 3;

long sequentialTotalTime = 0;
long parallelTotalTime = 0;

List<VoyageFuelResult> sequentialResults = new();
List<VoyageFuelResult> parallelResults = new();

// Последовательные вычисления.
Console.WriteLine("\nВыполнение последовательного расчёта:");

for (int i = 0; i < measurements; i++)
{
    var stopwatch = Stopwatch.StartNew();

    sequentialResults = fuelCalculator.CalculateSequential(fuelInputs);

    stopwatch.Stop();

    sequentialTotalTime += stopwatch.ElapsedMilliseconds;

    Console.WriteLine(
        $"Запуск {i + 1}: {stopwatch.ElapsedMilliseconds} мс"
    );
}

// Параллельные вычисления.
Console.WriteLine("\nВыполнение параллельного расчёта:");

for (int i = 0; i < measurements; i++)
{
    var stopwatch = Stopwatch.StartNew();

    parallelResults = fuelCalculator.CalculateParallel(fuelInputs);

    stopwatch.Stop();

    parallelTotalTime += stopwatch.ElapsedMilliseconds;

    Console.WriteLine(
        $"Запуск {i + 1}: {stopwatch.ElapsedMilliseconds} мс"
    );
}

// Параллельные вычисления с ограниченным количеством потоков.
int maxDegree = Math.Max(1, Environment.ProcessorCount / 2);

long limitedParallelTotalTime = 0;

List<VoyageFuelResult> limitedParallelResults = new();

Console.WriteLine(
    $"\nВыполнение параллельного расчёта с ограничением потоков ({maxDegree}):"
);

for (int i = 0; i < measurements; i++)
{
    var stopwatch = Stopwatch.StartNew();

    limitedParallelResults = fuelCalculator.CalculateParallel(
        fuelInputs,
        maxDegree
    );

    stopwatch.Stop();

    limitedParallelTotalTime += stopwatch.ElapsedMilliseconds;

    Console.WriteLine(
        $"Запуск {i + 1}: {stopwatch.ElapsedMilliseconds} мс"
    );
}

double limitedParallelAverage =
    limitedParallelTotalTime / (double)measurements;


// Рассчитываем среднее время выполнения.
double sequentialAverage =
    sequentialTotalTime / (double)measurements;

double parallelAverage =
    parallelTotalTime / (double)measurements;


// Проверяем совпадение результатов.
bool resultsMatch =
    sequentialResults.Count == parallelResults.Count &&
    sequentialResults.Count == limitedParallelResults.Count;

if (resultsMatch)
{
    for (int i = 0; i < sequentialResults.Count; i++)
    {
        // Сравниваем последовательный и параллельный расчёты.
        if (sequentialResults[i].VoyageId != parallelResults[i].VoyageId ||
            Math.Abs(
                sequentialResults[i].FuelConsumption -
                parallelResults[i].FuelConsumption
            ) > 0.001)
        {
            resultsMatch = false;
            break;
        }

        // Сравниваем последовательный расчёт
        // с параллельным расчётом с ограничением.
        if (sequentialResults[i].VoyageId != limitedParallelResults[i].VoyageId ||
            Math.Abs(
                sequentialResults[i].FuelConsumption -
                limitedParallelResults[i].FuelConsumption
            ) > 0.001)
        {
            resultsMatch = false;
            break;
        }
    }
}

Console.WriteLine("\n=== Результаты сравнения ===");

Console.WriteLine(
    $"Последовательный расчёт: {sequentialAverage:F2} мс"
);

Console.WriteLine(
    $"Параллельный расчёт: {parallelAverage:F2} мс"
);

Console.WriteLine(
    $"Параллельный расчёт ({maxDegree} потоков): {limitedParallelAverage:F2} мс"
);

Console.WriteLine(
    $"Результаты совпадают: {(resultsMatch ? "Да" : "Нет")}"
);

if (parallelAverage > 0)
{
    double speedup = sequentialAverage / parallelAverage;

    Console.WriteLine($"Коэффициент ускорения: {speedup:F2}");
}

// Демонстрируем несколько результатов.
Console.WriteLine("\nПримеры рассчитанного расхода топлива:");

foreach (var result in sequentialResults.Take(5))
{
    Console.WriteLine(
        $"{result.VoyageNumber}: {result.FuelConsumption:F2} тонн"
    );
}

// Записываем результаты в журнал.
log4netLogger.Info(
    $"Последовательный расчёт: {sequentialAverage:F2} мс. " +
    $"Параллельный расчёт: {parallelAverage:F2} мс. " +
    $"Параллельный расчёт с ограничением ({maxDegree}): {limitedParallelAverage:F2} мс. " +
    $"Количество рейсов: {voyageCount}. " +
    $"Совпадение результатов: {resultsMatch}."
);


if (!resultsMatch)
{
    throw new InvalidOperationException(
        "Результаты последовательного и параллельного расчётов не совпадают."
    );
}

Console.WriteLine("\nСравнение вычислений завершено.");


Console.WriteLine("\n5. Проверка внешней библиотеки:");

using (var notificationScope = serviceProvider.CreateScope())
{
    // Получаем сервис из внешней библиотеки через DI.
    var notificationService = notificationScope.ServiceProvider
        .GetRequiredService<IVoyageNotificationService>();

    // Формируем уведомление об отправлении.
    string departureNotification =
        notificationService.CreateDepartureNotification(
            voyage.Number,
            voyage.Ship.Name,
            voyage.Route.DeparturePort.Name,
            DateTime.Now
        );

    Console.WriteLine(departureNotification);

    // Формируем уведомление о прибытии.
    string arrivalNotification =
        notificationService.CreateArrivalNotification(
            voyage.Number,
            voyage.Ship.Name,
            voyage.Route.ArrivalPort.Name,
            DateTime.Now.AddHours(5)
        );

    Console.WriteLine(arrivalNotification);
}



Console.WriteLine("\n=== Демонстрация завершена ===");
