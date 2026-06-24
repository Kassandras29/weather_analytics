namespace WeatherAnalytics.Models;

public class AnalyticsResult
{
    public long Id { get; set; }

    public int CityId { get; set; }

    public string MetricName { get; set; } = string.Empty;
    public string PeriodType { get; set; } = string.Empty;

    public DateTime PeriodStart { get; set; }
    public DateTime PeriodEnd { get; set; }

    public decimal? AvgValue { get; set; }
    public decimal? MinValue { get; set; }
    public decimal? MaxValue { get; set; }
    public decimal? SumValue { get; set; }
}