using WeatherAnalytics.Database;
using WeatherAnalytics.Models;
using WeatherAnalytics.OpenMeteo;

namespace WeatherAnalytics.Services;

public class WeatherLoadService
{
    private readonly CityRepository _cityRepository = new();
    private readonly WeatherRepository _weatherRepository = new();
    private readonly DataLoadLogRepository _logRepository = new();
    private readonly OpenMeteoClient _openMeteoClient = new();

    public async Task LoadAsync(DateOnly startDate, DateOnly endDate)
    {
        var cities = await _cityRepository.GetAllAsync();

        foreach (var city in cities)
        {
            Console.WriteLine($"Загрузка данных: {city.Name}");

            try
            {
                var weatherDetails = await _openMeteoClient.LoadHistoricalDataAsync(
                    city,
                    startDate,
                    endDate);

                await _weatherRepository.SaveAsync(weatherDetails);

                await _logRepository.AddAsync(new DataLoadLog
                {
                    SourceName = "Open-Meteo",
                    CityId = city.Id,
                    StartDate = startDate.ToDateTime(TimeOnly.MinValue),
                    EndDate = endDate.ToDateTime(TimeOnly.MinValue),
                    Status = "success",
                    Message = $"Загружено записей: {weatherDetails.Count}"
                });

                Console.WriteLine($"Город {city.Name}: загружено {weatherDetails.Count} записей.");
            }
            catch (Exception ex)
            {
                await _logRepository.AddAsync(new DataLoadLog
                {
                    SourceName = "Open-Meteo",
                    CityId = city.Id,
                    StartDate = startDate.ToDateTime(TimeOnly.MinValue),
                    EndDate = endDate.ToDateTime(TimeOnly.MinValue),
                    Status = "error",
                    Message = ex.Message
                });

                Console.WriteLine($"Ошибка загрузки для города {city.Name}: {ex.Message}");
            }

            Console.WriteLine();
        }
    }
}