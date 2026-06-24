using WeatherAnalytics.Database;
using WeatherAnalytics.Models;

namespace WeatherAnalytics.Services;

public class ForecastService
{
    private readonly CityRepository _cityRepository = new();
    private readonly ForecastRepository _forecastRepository = new();

    public async Task GenerateAsync(DateOnly startDate, DateOnly endDate)
    {
        Console.WriteLine("Запуск построения прогноза");
        Console.WriteLine($"Период исторических данных: {startDate:yyyy-MM-dd} — {endDate:yyyy-MM-dd}");
        Console.WriteLine();

        var endDateTime = endDate.ToDateTime(TimeOnly.MaxValue);

        Console.WriteLine("Очистка старых прогнозов...");
        await _forecastRepository.ClearAsync();

        var cities = await _cityRepository.GetAllAsync();

        var allForecasts = new List<Forecast>();

        foreach (var city in cities)
        {
            Console.WriteLine($"Построение прогноза: {city.Name}");

            var dailyData = await _forecastRepository.GetLastDailyDataAsync(
                city.Id,
                endDateTime,
                30);

            var temperatureValues = dailyData
                .Where(x => x.AvgTemperature.HasValue)
                .Select(x => x.AvgTemperature!.Value)
                .ToList();

            if (temperatureValues.Count < 7)
            {
                Console.WriteLine($"Недостаточно данных для города {city.Name}.");
                continue;
            }

            var last7Temperatures = temperatureValues
                .TakeLast(7)
                .ToList();

            var movingAverage7 = Average(last7Temperatures);
            var average30 = Average(temperatureValues);
            var standardDeviation = StandardDeviation(temperatureValues, average30);
            var trend = LinearTrend(temperatureValues);

            var rainyDays = dailyData.Count(x => x.TotalPrecipitation.HasValue && x.TotalPrecipitation.Value > 0);
            var precipitationProbability = Math.Round((decimal)rainyDays / dailyData.Count * 100, 2);

            for (var day = 1; day <= 7; day++)
            {
                var forecastDate = endDate.ToDateTime(TimeOnly.MinValue).AddDays(day);

                var predictedTemperature = Math.Round(movingAverage7 + trend * day, 2);

                allForecasts.Add(new Forecast
                {
                    CityId = city.Id,
                    MetricName = "temperature",
                    ForecastDate = forecastDate,
                    PredictedValue = predictedTemperature,
                    LowerBound = Math.Round(predictedTemperature - standardDeviation, 2),
                    UpperBound = Math.Round(predictedTemperature + standardDeviation, 2),
                    Method = "moving_average_7_days_with_linear_trend"
                });

                allForecasts.Add(new Forecast
                {
                    CityId = city.Id,
                    MetricName = "precipitation_probability",
                    ForecastDate = forecastDate,
                    PredictedValue = precipitationProbability,
                    LowerBound = null,
                    UpperBound = null,
                    Method = "last_30_days_probability"
                });
            }

            allForecasts.Add(new Forecast
            {
                CityId = city.Id,
                MetricName = "temperature_trend",
                ForecastDate = endDate.ToDateTime(TimeOnly.MinValue).AddDays(1),
                PredictedValue = Math.Round(trend, 4),
                LowerBound = null,
                UpperBound = null,
                Method = "linear_regression_30_days"
            });

            Console.WriteLine($"Город {city.Name}: прогноз сформирован.");
        }

        Console.WriteLine();
        Console.WriteLine("Сохранение прогноза в базу данных...");

        await _forecastRepository.SaveAsync(allForecasts);

        Console.WriteLine($"Прогнозирование завершено. Сохранено прогнозов: {allForecasts.Count}");
    }

    private static decimal Average(List<decimal> values)
    {
        return values.Sum() / values.Count;
    }

    private static decimal StandardDeviation(List<decimal> values, decimal average)
    {
        if (values.Count <= 1)
        {
            return 0;
        }

        var variance = values
            .Select(value => Math.Pow((double)(value - average), 2))
            .Sum() / values.Count;

        return Math.Round((decimal)Math.Sqrt(variance), 2);
    }

    private static decimal LinearTrend(List<decimal> values)
    {
        var n = values.Count;

        if (n <= 1)
        {
            return 0;
        }

        decimal sumX = 0;
        decimal sumY = 0;
        decimal sumXY = 0;
        decimal sumX2 = 0;

        for (var i = 0; i < n; i++)
        {
            var x = i + 1;
            var y = values[i];

            sumX += x;
            sumY += y;
            sumXY += x * y;
            sumX2 += x * x;
        }

        var denominator = n * sumX2 - sumX * sumX;

        if (denominator == 0)
        {
            return 0;
        }

        var slope = (n * sumXY - sumX * sumY) / denominator;

        return slope;
    }
}