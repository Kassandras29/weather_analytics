using WeatherAnalytics.Database;
using WeatherAnalytics.Models;

namespace WeatherAnalytics.Services;

public class AnomalyDetectionService
{
    private readonly AnomalyRepository _anomalyRepository = new();

    public async Task DetectAsync(DateOnly startDate, DateOnly endDate)
    {
        Console.WriteLine("Запуск поиска погодных аномалий");
        Console.WriteLine($"Период: {startDate:yyyy-MM-dd} — {endDate:yyyy-MM-dd}");
        Console.WriteLine();

        var startDateTime = startDate.ToDateTime(TimeOnly.MinValue);
        var endDateTime = endDate.ToDateTime(TimeOnly.MaxValue);

        Console.WriteLine("Очистка старых аномалий...");
        await _anomalyRepository.ClearAsync();

        var anomalies = new List<Anomaly>();

        Console.WriteLine("Поиск аномально высокой и низкой температуры...");
        anomalies.AddRange(await _anomalyRepository.FindTemperatureAnomaliesAsync(
            startDateTime,
            endDateTime));

        Console.WriteLine("Поиск резких падений температуры...");
        anomalies.AddRange(await _anomalyRepository.FindSharpTemperatureDropsAsync(
            startDateTime,
            endDateTime));

        Console.WriteLine("Поиск высокого уровня осадков...");
        anomalies.AddRange(await _anomalyRepository.FindHighPrecipitationAnomaliesAsync(
            startDateTime,
            endDateTime));

        Console.WriteLine("Поиск сильного ветра...");
        anomalies.AddRange(await _anomalyRepository.FindStrongWindAnomaliesAsync(
            startDateTime,
            endDateTime));

        Console.WriteLine("Поиск длительных периодов без осадков...");
        anomalies.AddRange(await _anomalyRepository.FindLongDryPeriodsAsync(
            startDateTime,
            endDateTime));

        Console.WriteLine("Сохранение найденных аномалий...");
        await _anomalyRepository.SaveAsync(anomalies);

        Console.WriteLine($"Поиск аномалий завершен. Найдено аномалий: {anomalies.Count}");
    }
}