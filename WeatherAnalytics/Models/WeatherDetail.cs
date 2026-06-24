namespace WeatherAnalytics.Models;

public class WeatherDetail
{
    public long Id { get; set; }
    public int CityId { get; set; }

    public DateTime ObservationDateTime { get; set; }

    public decimal? Temperature { get; set; }
    public decimal? Humidity { get; set; }
    public decimal? Pressure { get; set; }
    public decimal? WindSpeed { get; set; }
    public decimal? Precipitation { get; set; }
    public decimal? CloudCover { get; set; }
}