using System.Text.Json.Serialization;

namespace WeatherAnalytics.OpenMeteo;

public class OpenMeteoResponse
{
    [JsonPropertyName("hourly")]
    public OpenMeteoHourlyData Hourly { get; set; } = new();
}

public class OpenMeteoHourlyData
{
    [JsonPropertyName("time")]
    public List<string> Time { get; set; } = new();

    [JsonPropertyName("temperature_2m")]
    public List<double?> Temperature { get; set; } = new();

    [JsonPropertyName("relative_humidity_2m")]
    public List<double?> Humidity { get; set; } = new();

    [JsonPropertyName("surface_pressure")]
    public List<double?> Pressure { get; set; } = new();

    [JsonPropertyName("wind_speed_10m")]
    public List<double?> WindSpeed { get; set; } = new();

    [JsonPropertyName("precipitation")]
    public List<double?> Precipitation { get; set; } = new();

    [JsonPropertyName("cloud_cover")]
    public List<double?> CloudCover { get; set; } = new();
}