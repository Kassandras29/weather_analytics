using WeatherAnalytics.Services;

var command = args.FirstOrDefault(x => !x.StartsWith("--"))?.ToLowerInvariant();

if (string.IsNullOrWhiteSpace(command))
{
    PrintHelp();
    return;
}

var options = ParseOptions(args);

var startDate = GetDateOption(options, "start", new DateOnly(2023, 1, 1));
var requestedEndDate = GetDateOption(options, "end", new DateOnly(2026, 12, 31));

var availableEndDate = DateOnly.FromDateTime(DateTime.Today.AddDays(-1));

var endDate = requestedEndDate > availableEndDate
    ? availableEndDate
    : requestedEndDate;

Console.WriteLine($"Команда: {command}");
Console.WriteLine($"Период: {startDate:yyyy-MM-dd} — {endDate:yyyy-MM-dd}");
Console.WriteLine();

switch (command)
{
    case "load":
    {
        var service = new WeatherLoadService();
        await service.LoadAsync(startDate, endDate);
        break;
    }

    case "analyze":
    {
        var service = new WeatherAnalyticsService();
        await service.AnalyzeAsync(startDate, endDate);
        break;
    }

    case "anomalies":
    {
        var service = new AnomalyDetectionService();
        await service.DetectAsync(startDate, endDate);
        break;
    }

    case "forecast":
    {
        var service = new ForecastService();
        await service.GenerateAsync(startDate, endDate);
        break;
    }

    case "report":
    {
        var outputPath = options.TryGetValue("output", out var output)
            ? output
            : "weather_report.pdf";

        var service = new PdfReportService();
        await service.GenerateAsync(startDate, endDate, outputPath);

        break;
    }

    case "all":
    {
        var outputPath = options.TryGetValue("output", out var output)
            ? output
            : "weather_report.pdf";

        var loadService = new WeatherLoadService();
        var analyticsService = new WeatherAnalyticsService();
        var anomalyService = new AnomalyDetectionService();
        var forecastService = new ForecastService();
        var reportService = new PdfReportService();

        await loadService.LoadAsync(startDate, endDate);
        await analyticsService.AnalyzeAsync(startDate, endDate);
        await anomalyService.DetectAsync(startDate, endDate);
        await forecastService.GenerateAsync(startDate, endDate);
        await reportService.GenerateAsync(startDate, endDate, outputPath);

        break;
    }

    default:
    {
        Console.WriteLine($"Неизвестная команда: {command}");
        PrintHelp();
        break;
    }
}

Console.WriteLine();
Console.WriteLine("Работа приложения завершена.");

static Dictionary<string, string> ParseOptions(string[] args)
{
    var options = new Dictionary<string, string>();

    for (var i = 0; i < args.Length; i++)
    {
        var current = args[i];

        if (!current.StartsWith("--"))
        {
            continue;
        }

        var key = current.TrimStart('-');

        if (i + 1 < args.Length && !args[i + 1].StartsWith("--"))
        {
            options[key] = args[i + 1];
            i++;
        }
    }

    return options;
}

static DateOnly GetDateOption(
    Dictionary<string, string> options,
    string name,
    DateOnly defaultValue)
{
    if (!options.TryGetValue(name, out var value))
    {
        return defaultValue;
    }

    if (DateOnly.TryParse(value, out var date))
    {
        return date;
    }

    Console.WriteLine($"Некорректная дата для параметра --{name}: {value}");
    Console.WriteLine($"Будет использовано значение по умолчанию: {defaultValue:yyyy-MM-dd}");

    return defaultValue;
}

static void PrintHelp()
{
    Console.WriteLine("Использование:");
    Console.WriteLine();
    Console.WriteLine("  WeatherAnalytics load --start 2023-01-01 --end 2026-12-31");
    Console.WriteLine("  WeatherAnalytics analyze --start 2023-01-01 --end 2026-12-31");
    Console.WriteLine("  WeatherAnalytics anomalies --start 2023-01-01 --end 2026-12-31");
    Console.WriteLine("  WeatherAnalytics forecast --start 2023-01-01 --end 2026-12-31");
    Console.WriteLine("  WeatherAnalytics report --start 2023-01-01 --end 2026-12-31 --output weather_report.pdf");
    Console.WriteLine("  WeatherAnalytics all --start 2023-01-01 --end 2026-12-31 --output weather_report.pdf");
    Console.WriteLine();
    Console.WriteLine("Команды:");
    Console.WriteLine("  load       загрузка данных из Open-Meteo");
    Console.WriteLine("  analyze    расчет аналитических показателей");
    Console.WriteLine("  anomalies  поиск погодных аномалий");
    Console.WriteLine("  forecast   построение прогноза");
    Console.WriteLine("  report     формирование PDF-отчета");
    Console.WriteLine("  all        полный запуск: load + analyze + anomalies + forecast + report");
}