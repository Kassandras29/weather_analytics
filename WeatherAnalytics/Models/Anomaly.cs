namespace WeatherAnalytics.Models;

public class Anomaly
{
    public long Id { get; set; }

    public int CityId { get; set; }
    public long WeatherDetailId { get; set; }

    public string AnomalyType { get; set; } = string.Empty;
    public string MetricName { get; set; } = string.Empty;

    public decimal? ActualValue { get; set; }
    public decimal? ExpectedValue { get; set; }

    public string Description { get; set; } = string.Empty;
}