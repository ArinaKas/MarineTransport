using Microsoft.Extensions.Logging;
using MarineTransport.Tdd.Models;
using MarineTransport.Tdd.Services;

using System.Reflection;
using log4net;
using log4net.Config;

// Создаём папку для файлов логирования.
string logDirectory = Path.Combine(
    AppContext.BaseDirectory,
    "logs"
);

Directory.CreateDirectory(logDirectory);

// Передаём путь к папке в конфигурацию log4net.
GlobalContext.Properties["LogDirectory"] = logDirectory;

// Загружаем конфигурацию log4net.
var logRepository = LogManager.GetRepository(
    Assembly.GetEntryAssembly()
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

// Создаём фабрику логирования с выводом сообщений в консоль.
using var loggerFactory = LoggerFactory.Create(builder =>
{
    builder.AddConsole();
    builder.SetMinimumLevel(LogLevel.Information);
});

// Создаём логгер для сервиса рейсов.
var logger = loggerFactory.CreateLogger<VoyageService>();

// Создаём сервис и передаём ему логгер.
var voyageService = new VoyageService(logger);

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

    log4netLogger.Warn(
        "Попытка выполнить отправление без назначенного экипажа.",
        ex
    );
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

Console.WriteLine("\n=== Демонстрация завершена ===");
