using WeatherAnalytics.Database;
using WeatherAnalytics.Models;

namespace WeatherAnalytics.Services;

public class WeatherAnalyticsService
{
    private readonly AnalyticsRepository _analyticsRepository = new();

    public async Task AnalyzeAsync(DateOnly startDate, DateOnly endDate)
    {
        Console.WriteLine("Запуск аналитической обработки данных");
        Console.WriteLine($"Период: {startDate:yyyy-MM-dd} — {endDate:yyyy-MM-dd}");
        Console.WriteLine();

        var startDateTime = startDate.ToDateTime(TimeOnly.MinValue);
        var endDateTime = endDate.ToDateTime(TimeOnly.MaxValue);

        Console.WriteLine("Очистка старых результатов аналитики...");
        await _analyticsRepository.ClearAsync();

        var allResults = new List<AnalyticsResult>();

        Console.WriteLine("Расчет общей статистики по температуре...");
        allResults.AddRange(await _analyticsRepository.CalculateOverallAsync(
            "temperature",
            "temperature",
            startDateTime,
            endDateTime));

        Console.WriteLine("Расчет общей статистики по влажности...");
        allResults.AddRange(await _analyticsRepository.CalculateOverallAsync(
            "humidity",
            "humidity",
            startDateTime,
            endDateTime));

        Console.WriteLine("Расчет общей статистики по давлению...");
        allResults.AddRange(await _analyticsRepository.CalculateOverallAsync(
            "pressure",
            "pressure",
            startDateTime,
            endDateTime));

        Console.WriteLine("Расчет общей статистики по скорости ветра...");
        allResults.AddRange(await _analyticsRepository.CalculateOverallAsync(
            "wind_speed",
            "wind_speed",
            startDateTime,
            endDateTime));

        Console.WriteLine("Расчет общей статистики по осадкам...");
        allResults.AddRange(await _analyticsRepository.CalculateOverallAsync(
            "precipitation",
            "precipitation",
            startDateTime,
            endDateTime));

        Console.WriteLine("Расчет общей статистики по облачности...");
        allResults.AddRange(await _analyticsRepository.CalculateOverallAsync(
            "cloud_cover",
            "cloud_cover",
            startDateTime,
            endDateTime));

        Console.WriteLine("Расчет температуры по месяцам...");
        allResults.AddRange(await _analyticsRepository.CalculateMonthlyTemperatureAsync(
            startDateTime,
            endDateTime));

        Console.WriteLine("Расчет температуры по годам...");
        allResults.AddRange(await _analyticsRepository.CalculateYearlyTemperatureAsync(
            startDateTime,
            endDateTime));

        Console.WriteLine("Расчет температуры по сезонам...");
        allResults.AddRange(await _analyticsRepository.CalculateSeasonalTemperatureAsync(
            startDateTime,
            endDateTime));

        Console.WriteLine("Расчет осадков по месяцам...");
        allResults.AddRange(await _analyticsRepository.CalculateMonthlyPrecipitationAsync(
            startDateTime,
            endDateTime));

        Console.WriteLine("Сохранение результатов аналитики...");
        await _analyticsRepository.SaveAsync(allResults);

        Console.WriteLine($"Аналитика завершена. Сохранено результатов: {allResults.Count}");
    }
}