using Dapper;
using WeatherAnalytics.Models;

namespace WeatherAnalytics.Database;

public class AnomalyRepository
{
    public async Task ClearAsync()
    {
        await using var connection = DatabaseConnectionFactory.CreateConnection();

        const string sql = """
            DELETE FROM anomalies;
            """;

        await connection.ExecuteAsync(sql);
    }

    public async Task SaveAsync(List<Anomaly> anomalies)
    {
        if (anomalies.Count == 0)
        {
            return;
        }

        await using var connection = DatabaseConnectionFactory.CreateConnection();

        const string sql = """
            INSERT INTO anomalies
            (
                city_id,
                weather_detail_id,
                anomaly_type,
                metric_name,
                actual_value,
                expected_value,
                description
            )
            VALUES
            (
                @CityId,
                @WeatherDetailId,
                @AnomalyType,
                @MetricName,
                @ActualValue,
                @ExpectedValue,
                @Description
            );
            """;

        await connection.ExecuteAsync(sql, anomalies);
    }

    public async Task<List<Anomaly>> FindTemperatureAnomaliesAsync(
        DateTime startDate,
        DateTime endDate)
    {
        await using var connection = DatabaseConnectionFactory.CreateConnection();

        const string sql = """
            WITH monthly_stats AS (
                SELECT
                    city_id,
                    EXTRACT(MONTH FROM observation_datetime) AS month_number,
                    AVG(temperature) AS avg_temperature,
                    STDDEV(temperature) AS std_temperature
                FROM weather_details
                WHERE observation_datetime >= @StartDate
                  AND observation_datetime <= @EndDate
                  AND temperature IS NOT NULL
                GROUP BY city_id, EXTRACT(MONTH FROM observation_datetime)
            )
            SELECT
                wd.city_id AS "CityId",
                wd.id AS "WeatherDetailId",
                CASE
                    WHEN wd.temperature > ms.avg_temperature + 2 * ms.std_temperature 
                        THEN 'high_temperature'
                    ELSE 'low_temperature'
                END AS "AnomalyType",
                'temperature' AS "MetricName",
                wd.temperature AS "ActualValue",
                ms.avg_temperature AS "ExpectedValue",
                CASE
                    WHEN wd.temperature > ms.avg_temperature + 2 * ms.std_temperature 
                        THEN 'Температура значительно выше типичного значения для данного месяца.'
                    ELSE 'Температура значительно ниже типичного значения для данного месяца.'
                END AS "Description"
            FROM weather_details wd
            JOIN monthly_stats ms 
              ON ms.city_id = wd.city_id
             AND ms.month_number = EXTRACT(MONTH FROM wd.observation_datetime)
            WHERE wd.observation_datetime >= @StartDate
              AND wd.observation_datetime <= @EndDate
              AND wd.temperature IS NOT NULL
              AND ms.std_temperature IS NOT NULL
              AND (
                    wd.temperature > ms.avg_temperature + 2 * ms.std_temperature
                 OR wd.temperature < ms.avg_temperature - 2 * ms.std_temperature
              );
            """;

        var result = await connection.QueryAsync<Anomaly>(
            sql,
            new
            {
                StartDate = startDate,
                EndDate = endDate
            });

        return result.ToList();
    }

    public async Task<List<Anomaly>> FindSharpTemperatureDropsAsync(
        DateTime startDate,
        DateTime endDate)
    {
        await using var connection = DatabaseConnectionFactory.CreateConnection();

        const string sql = """
            WITH daily_temperature AS (
                SELECT
                    city_id,
                    DATE_TRUNC('day', observation_datetime) AS day_date,
                    MIN(id) AS weather_detail_id,
                    AVG(temperature) AS avg_temperature
                FROM weather_details
                WHERE observation_datetime >= @StartDate
                  AND observation_datetime <= @EndDate
                  AND temperature IS NOT NULL
                GROUP BY city_id, DATE_TRUNC('day', observation_datetime)
            ),
            temperature_with_previous AS (
                SELECT
                    city_id,
                    day_date,
                    weather_detail_id,
                    avg_temperature,
                    LAG(avg_temperature) OVER (
                        PARTITION BY city_id 
                        ORDER BY day_date
                    ) AS previous_avg_temperature
                FROM daily_temperature
            )
            SELECT
                city_id AS "CityId",
                weather_detail_id AS "WeatherDetailId",
                'sharp_temperature_drop' AS "AnomalyType",
                'temperature' AS "MetricName",
                avg_temperature AS "ActualValue",
                previous_avg_temperature AS "ExpectedValue",
                'Резкое падение средней температуры по сравнению с предыдущим днем.' AS "Description"
            FROM temperature_with_previous
            WHERE previous_avg_temperature IS NOT NULL
              AND previous_avg_temperature - avg_temperature > 10;
            """;

        var result = await connection.QueryAsync<Anomaly>(
            sql,
            new
            {
                StartDate = startDate,
                EndDate = endDate
            });

        return result.ToList();
    }

    public async Task<List<Anomaly>> FindHighPrecipitationAnomaliesAsync(
        DateTime startDate,
        DateTime endDate)
    {
        await using var connection = DatabaseConnectionFactory.CreateConnection();

        const string sql = """
            WITH daily_precipitation AS (
                SELECT
                    city_id,
                    DATE_TRUNC('day', observation_datetime) AS day_date,
                    MIN(id) AS weather_detail_id,
                    SUM(precipitation) AS total_precipitation
                FROM weather_details
                WHERE observation_datetime >= @StartDate
                  AND observation_datetime <= @EndDate
                  AND precipitation IS NOT NULL
                GROUP BY city_id, DATE_TRUNC('day', observation_datetime)
            )
            SELECT
                city_id AS "CityId",
                weather_detail_id AS "WeatherDetailId",
                'high_precipitation' AS "AnomalyType",
                'precipitation' AS "MetricName",
                total_precipitation AS "ActualValue",
                20 AS "ExpectedValue",
                'Суточное количество осадков превышает заданный порог 20 мм.' AS "Description"
            FROM daily_precipitation
            WHERE total_precipitation > 20;
            """;

        var result = await connection.QueryAsync<Anomaly>(
            sql,
            new
            {
                StartDate = startDate,
                EndDate = endDate
            });

        return result.ToList();
    }

    public async Task<List<Anomaly>> FindStrongWindAnomaliesAsync(
        DateTime startDate,
        DateTime endDate)
    {
        await using var connection = DatabaseConnectionFactory.CreateConnection();

        const string sql = """
            SELECT
                city_id AS "CityId",
                id AS "WeatherDetailId",
                'strong_wind' AS "AnomalyType",
                'wind_speed' AS "MetricName",
                wind_speed AS "ActualValue",
                15 AS "ExpectedValue",
                'Скорость ветра превышает заданный порог 15 м/с.' AS "Description"
            FROM weather_details
            WHERE observation_datetime >= @StartDate
              AND observation_datetime <= @EndDate
              AND wind_speed IS NOT NULL
              AND wind_speed > 15;
            """;

        var result = await connection.QueryAsync<Anomaly>(
            sql,
            new
            {
                StartDate = startDate,
                EndDate = endDate
            });

        return result.ToList();
    }

    public async Task<List<Anomaly>> FindLongDryPeriodsAsync(
        DateTime startDate,
        DateTime endDate)
    {
        await using var connection = DatabaseConnectionFactory.CreateConnection();

        const string sql = """
            WITH daily_precipitation AS (
                SELECT
                    city_id,
                    DATE_TRUNC('day', observation_datetime) AS day_date,
                    MIN(id) AS weather_detail_id,
                    SUM(precipitation) AS total_precipitation
                FROM weather_details
                WHERE observation_datetime >= @StartDate
                  AND observation_datetime <= @EndDate
                  AND precipitation IS NOT NULL
                GROUP BY city_id, DATE_TRUNC('day', observation_datetime)
            ),
            marked_days AS (
                SELECT
                    city_id,
                    day_date,
                    weather_detail_id,
                    total_precipitation,
                    CASE 
                        WHEN total_precipitation <= 0 THEN 1 
                        ELSE 0 
                    END AS is_dry
                FROM daily_precipitation
            ),
            grouped_days AS (
                SELECT
                    city_id,
                    day_date,
                    weather_detail_id,
                    total_precipitation,
                    is_dry,
                    SUM(
                        CASE 
                            WHEN is_dry = 0 THEN 1 
                            ELSE 0 
                        END
                    ) OVER (
                        PARTITION BY city_id 
                        ORDER BY day_date
                    ) AS dry_group
                FROM marked_days
            ),
            dry_periods AS (
                SELECT
                    city_id,
                    MAX(weather_detail_id) AS weather_detail_id,
                    MIN(day_date) AS start_day,
                    MAX(day_date) AS end_day,
                    COUNT(*) AS dry_days_count
                FROM grouped_days
                WHERE is_dry = 1
                GROUP BY city_id, dry_group
                HAVING COUNT(*) >= 7
            )
            SELECT
                city_id AS "CityId",
                weather_detail_id AS "WeatherDetailId",
                'long_dry_period' AS "AnomalyType",
                'precipitation' AS "MetricName",
                dry_days_count AS "ActualValue",
                7 AS "ExpectedValue",
                'Длительный период без осадков: ' 
                    || dry_days_count 
                    || ' дней подряд.' AS "Description"
            FROM dry_periods;
            """;

        var result = await connection.QueryAsync<Anomaly>(
            sql,
            new
            {
                StartDate = startDate,
                EndDate = endDate
            });

        return result.ToList();
    }
}