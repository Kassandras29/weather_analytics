namespace WeatherAnalytics.Models;

public class DataLoadLog
{
    public long Id { get; set; }

    public string SourceName { get; set; } = string.Empty;
    public int? CityId { get; set; }

    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }

    public string Status { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}