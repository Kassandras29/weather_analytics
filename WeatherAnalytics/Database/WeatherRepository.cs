using Dapper;
using WeatherAnalytics.Models;

namespace WeatherAnalytics.Database;

public class WeatherRepository
{
    public async Task SaveAsync(List<WeatherDetail> weatherDetails)
    {
        if (weatherDetails.Count == 0)
        {
            return;
        }

        await using var connection = DatabaseConnectionFactory.CreateConnection();
        await connection.OpenAsync();

        await using var transaction = await connection.BeginTransactionAsync();

        const string sql = """
                           INSERT INTO weather_details
                           (
                               city_id,
                               observation_datetime,
                               temperature,
                               humidity,
                               pressure,
                               wind_speed,
                               precipitation,
                               cloud_cover
                           )
                           VALUES
                           (
                               @CityId,
                               @ObservationDateTime,
                               @Temperature,
                               @Humidity,
                               @Pressure,
                               @WindSpeed,
                               @Precipitation,
                               @CloudCover
                           )
                           ON CONFLICT (city_id, observation_datetime)
                           DO UPDATE SET
                               temperature = EXCLUDED.temperature,
                               humidity = EXCLUDED.humidity,
                               pressure = EXCLUDED.pressure,
                               wind_speed = EXCLUDED.wind_speed,
                               precipitation = EXCLUDED.precipitation,
                               cloud_cover = EXCLUDED.cloud_cover;
                           """;

        foreach (var item in weatherDetails)
        {
            await connection.ExecuteAsync(sql, item, transaction);
        }

        await transaction.CommitAsync();
    }
}