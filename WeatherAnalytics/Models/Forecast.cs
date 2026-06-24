namespace WeatherAnalytics.Models;

public class Forecast
{
    public long Id { get; set; }

    public int CityId { get; set; }

    public string MetricName { get; set; } = string.Empty;

    public DateTime ForecastDate { get; set; }

    public decimal? PredictedValue { get; set; }

    public decimal? LowerBound { get; set; }
    public decimal? UpperBound { get; set; }

    public string Method { get; set; } = string.Empty;
}

public class ForecastSourceData
{
    public DateTime DayDate { get; set; }

    public decimal? AvgTemperature { get; set; }
    public decimal? TotalPrecipitation { get; set; }
}