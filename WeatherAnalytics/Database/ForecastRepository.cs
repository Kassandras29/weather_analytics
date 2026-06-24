using Dapper;
using WeatherAnalytics.Models;

namespace WeatherAnalytics.Database;

public class ForecastRepository
{
    public async Task ClearAsync()
    {
        await using var connection = DatabaseConnectionFactory.CreateConnection();

        const string sql = """
            DELETE FROM forecasts;
            """;

        await connection.ExecuteAsync(sql);
    }

    public async Task SaveAsync(List<Forecast> forecasts)
    {
        if (forecasts.Count == 0)
        {
            return;
        }

        await using var connection = DatabaseConnectionFactory.CreateConnection();

        const string sql = """
            INSERT INTO forecasts
            (
                city_id,
                metric_name,
                forecast_date,
                predicted_value,
                lower_bound,
                upper_bound,
                method
            )
            VALUES
            (
                @CityId,
                @MetricName,
                @ForecastDate,
                @PredictedValue,
                @LowerBound,
                @UpperBound,
                @Method
            );
            """;

        await connection.ExecuteAsync(sql, forecasts);
    }

    public async Task<List<ForecastSourceData>> GetLastDailyDataAsync(
        int cityId,
        DateTime endDate,
        int daysCount)
    {
        await using var connection = DatabaseConnectionFactory.CreateConnection();

        var startDate = endDate.Date.AddDays(-daysCount + 1);

        const string sql = """
            SELECT
                DATE_TRUNC('day', observation_datetime) AS "DayDate",
                AVG(temperature) AS "AvgTemperature",
                SUM(precipitation) AS "TotalPrecipitation"
            FROM weather_details
            WHERE city_id = @CityId
              AND observation_datetime >= @StartDate
              AND observation_datetime <= @EndDate
            GROUP BY DATE_TRUNC('day', observation_datetime)
            ORDER BY "DayDate";
            """;

        var result = await connection.QueryAsync<ForecastSourceData>(
            sql,
            new
            {
                CityId = cityId,
                StartDate = startDate,
                EndDate = endDate
            });

        return result.ToList();
    }
}