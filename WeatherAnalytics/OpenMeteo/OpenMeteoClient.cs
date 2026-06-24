using System.Globalization;
using System.Text.Json;
using WeatherAnalytics.Models;

namespace WeatherAnalytics.OpenMeteo;

public class OpenMeteoClient
{
    private readonly HttpClient _httpClient = new();

    public async Task<List<WeatherDetail>> LoadHistoricalDataAsync(
        City city,
        DateOnly startDate,
        DateOnly endDate)
    {
        var latitude = city.Latitude.ToString(CultureInfo.InvariantCulture);
        var longitude = city.Longitude.ToString(CultureInfo.InvariantCulture);

        var hourlyParameters =
            "temperature_2m,relative_humidity_2m,surface_pressure,wind_speed_10m,precipitation,cloud_cover";

        var url =
            "https://archive-api.open-meteo.com/v1/archive" +
            $"?latitude={latitude}" +
            $"&longitude={longitude}" +
            $"&start_date={startDate:yyyy-MM-dd}" +
            $"&end_date={endDate:yyyy-MM-dd}" +
            $"&hourly={hourlyParameters}" +
            "&timezone=Europe%2FMoscow" +
            "&wind_speed_unit=ms";

        var json = await _httpClient.GetStringAsync(url);

        var response = JsonSerializer.Deserialize<OpenMeteoResponse>(
            json,
            new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

        if (response?.Hourly == null || response.Hourly.Time.Count == 0)
        {
            throw new Exception($"Open-Meteo не вернул данные для города {city.Name}.");
        }

        var result = new List<WeatherDetail>();

        for (var i = 0; i < response.Hourly.Time.Count; i++)
        {
            result.Add(new WeatherDetail
            {
                CityId = city.Id,
                ObservationDateTime = DateTime.Parse(response.Hourly.Time[i]),

                Temperature = ToDecimal(GetValue(response.Hourly.Temperature, i)),
                Humidity = ToDecimal(GetValue(response.Hourly.Humidity, i)),
                Pressure = ToDecimal(GetValue(response.Hourly.Pressure, i)),
                WindSpeed = ToDecimal(GetValue(response.Hourly.WindSpeed, i)),
                Precipitation = ToDecimal(GetValue(response.Hourly.Precipitation, i)),
                CloudCover = ToDecimal(GetValue(response.Hourly.CloudCover, i))
            });
        }

        return result;
    }

    private static double? GetValue(List<double?> values, int index)
    {
        return index < values.Count ? values[index] : null;
    }

    private static decimal? ToDecimal(double? value)
    {
        return value.HasValue
            ? Math.Round((decimal)value.Value, 2)
            : null;
    }
}