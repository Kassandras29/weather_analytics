using Dapper;
using WeatherAnalytics.Models;

namespace WeatherAnalytics.Database;

public class AnalyticsRepository
{
    public async Task ClearAsync()
    {
        await using var connection = DatabaseConnectionFactory.CreateConnection();

        const string sql = """
            DELETE FROM analytics_results;
            """;

        await connection.ExecuteAsync(sql);
    }

    public async Task SaveAsync(List<AnalyticsResult> results)
    {
        if (results.Count == 0)
        {
            return;
        }

        await using var connection = DatabaseConnectionFactory.CreateConnection();

        const string sql = """
            INSERT INTO analytics_results
            (
                city_id,
                metric_name,
                period_type,
                period_start,
                period_end,
                avg_value,
                min_value,
                max_value,
                sum_value
            )
            VALUES
            (
                @CityId,
                @MetricName,
                @PeriodType,
                @PeriodStart,
                @PeriodEnd,
                @AvgValue,
                @MinValue,
                @MaxValue,
                @SumValue
            );
            """;

        await connection.ExecuteAsync(sql, results);
    }

    public async Task<List<AnalyticsResult>> CalculateOverallAsync(
        string metricName,
        string columnName,
        DateTime startDate,
        DateTime endDate)
    {
        await using var connection = DatabaseConnectionFactory.CreateConnection();

        var sql = $"""
            SELECT
                city_id AS "CityId",
                '{metricName}' AS "MetricName",
                'overall' AS "PeriodType",
                @StartDate AS "PeriodStart",
                @EndDate AS "PeriodEnd",
                AVG({columnName}) AS "AvgValue",
                MIN({columnName}) AS "MinValue",
                MAX({columnName}) AS "MaxValue",
                SUM({columnName}) AS "SumValue"
            FROM weather_details
            WHERE observation_datetime >= @StartDate
              AND observation_datetime <= @EndDate
              AND {columnName} IS NOT NULL
            GROUP BY city_id;
            """;

        var result = await connection.QueryAsync<AnalyticsResult>(
            sql,
            new
            {
                StartDate = startDate,
                EndDate = endDate
            });

        return result.ToList();
    }

    public async Task<List<AnalyticsResult>> CalculateMonthlyTemperatureAsync(
        DateTime startDate,
        DateTime endDate)
    {
        await using var connection = DatabaseConnectionFactory.CreateConnection();

        const string sql = """
            SELECT
                city_id AS "CityId",
                'temperature' AS "MetricName",
                'month' AS "PeriodType",
                DATE_TRUNC('month', observation_datetime) AS "PeriodStart",
                DATE_TRUNC('month', observation_datetime) + INTERVAL '1 month - 1 day' AS "PeriodEnd",
                AVG(temperature) AS "AvgValue",
                MIN(temperature) AS "MinValue",
                MAX(temperature) AS "MaxValue",
                NULL AS "SumValue"
            FROM weather_details
            WHERE observation_datetime >= @StartDate
              AND observation_datetime <= @EndDate
              AND temperature IS NOT NULL
            GROUP BY city_id, DATE_TRUNC('month', observation_datetime)
            ORDER BY city_id, "PeriodStart";
            """;

        var result = await connection.QueryAsync<AnalyticsResult>(
            sql,
            new
            {
                StartDate = startDate,
                EndDate = endDate
            });

        return result.ToList();
    }

    public async Task<List<AnalyticsResult>> CalculateYearlyTemperatureAsync(
        DateTime startDate,
        DateTime endDate)
    {
        await using var connection = DatabaseConnectionFactory.CreateConnection();

        const string sql = """
            SELECT
                city_id AS "CityId",
                'temperature' AS "MetricName",
                'year' AS "PeriodType",
                DATE_TRUNC('year', observation_datetime) AS "PeriodStart",
                DATE_TRUNC('year', observation_datetime) + INTERVAL '1 year - 1 day' AS "PeriodEnd",
                AVG(temperature) AS "AvgValue",
                MIN(temperature) AS "MinValue",
                MAX(temperature) AS "MaxValue",
                NULL AS "SumValue"
            FROM weather_details
            WHERE observation_datetime >= @StartDate
              AND observation_datetime <= @EndDate
              AND temperature IS NOT NULL
            GROUP BY city_id, DATE_TRUNC('year', observation_datetime)
            ORDER BY city_id, "PeriodStart";
            """;

        var result = await connection.QueryAsync<AnalyticsResult>(
            sql,
            new
            {
                StartDate = startDate,
                EndDate = endDate
            });

        return result.ToList();
    }

    public async Task<List<AnalyticsResult>> CalculateSeasonalTemperatureAsync(
        DateTime startDate,
        DateTime endDate)
    {
        await using var connection = DatabaseConnectionFactory.CreateConnection();

        const string sql = """
            SELECT
                city_id AS "CityId",
                'temperature' AS "MetricName",
                'season' AS "PeriodType",

                MIN(observation_datetime) AS "PeriodStart",
                MAX(observation_datetime) AS "PeriodEnd",

                AVG(temperature) AS "AvgValue",
                MIN(temperature) AS "MinValue",
                MAX(temperature) AS "MaxValue",
                NULL AS "SumValue"
            FROM weather_details
            WHERE observation_datetime >= @StartDate
              AND observation_datetime <= @EndDate
              AND temperature IS NOT NULL
            GROUP BY
                city_id,
                EXTRACT(YEAR FROM observation_datetime),
                CASE
                    WHEN EXTRACT(MONTH FROM observation_datetime) IN (12, 1, 2) THEN 'winter'
                    WHEN EXTRACT(MONTH FROM observation_datetime) IN (3, 4, 5) THEN 'spring'
                    WHEN EXTRACT(MONTH FROM observation_datetime) IN (6, 7, 8) THEN 'summer'
                    ELSE 'autumn'
                END
            ORDER BY city_id, "PeriodStart";
            """;

        var result = await connection.QueryAsync<AnalyticsResult>(
            sql,
            new
            {
                StartDate = startDate,
                EndDate = endDate
            });

        return result.ToList();
    }

    public async Task<List<AnalyticsResult>> CalculateMonthlyPrecipitationAsync(
        DateTime startDate,
        DateTime endDate)
    {
        await using var connection = DatabaseConnectionFactory.CreateConnection();

        const string sql = """
            SELECT
                city_id AS "CityId",
                'precipitation' AS "MetricName",
                'month' AS "PeriodType",
                DATE_TRUNC('month', observation_datetime) AS "PeriodStart",
                DATE_TRUNC('month', observation_datetime) + INTERVAL '1 month - 1 day' AS "PeriodEnd",
                AVG(precipitation) AS "AvgValue",
                MIN(precipitation) AS "MinValue",
                MAX(precipitation) AS "MaxValue",
                SUM(precipitation) AS "SumValue"
            FROM weather_details
            WHERE observation_datetime >= @StartDate
              AND observation_datetime <= @EndDate
              AND precipitation IS NOT NULL
            GROUP BY city_id, DATE_TRUNC('month', observation_datetime)
            ORDER BY city_id, "PeriodStart";
            """;

        var result = await connection.QueryAsync<AnalyticsResult>(
            sql,
            new
            {
                StartDate = startDate,
                EndDate = endDate
            });

        return result.ToList();
    }
}