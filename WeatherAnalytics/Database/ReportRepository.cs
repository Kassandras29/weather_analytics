using Dapper;

namespace WeatherAnalytics.Database;

public class ReportRepository
{
    public async Task<ReportSummary> GetSummaryAsync()
    {
        await using var connection = DatabaseConnectionFactory.CreateConnection();

        const string sql = """
            SELECT
                (SELECT COUNT(*) FROM cities) AS "CitiesCount",
                (SELECT COUNT(*) FROM weather_details) AS "WeatherRecordsCount",
                (SELECT COUNT(*) FROM analytics_results) AS "AnalyticsResultsCount",
                (SELECT COUNT(*) FROM anomalies) AS "AnomaliesCount",
                (SELECT COUNT(*) FROM forecasts) AS "ForecastsCount";
            """;

        return await connection.QuerySingleAsync<ReportSummary>(sql);
    }

    public async Task<List<CityOverallStatistics>> GetCityOverallStatisticsAsync()
    {
        await using var connection = DatabaseConnectionFactory.CreateConnection();

        const string sql = """
            SELECT
                c.name AS "CityName",

                MAX(CASE WHEN ar.metric_name = 'temperature' THEN ar.avg_value END) AS "AvgTemperature",
                MAX(CASE WHEN ar.metric_name = 'temperature' THEN ar.min_value END) AS "MinTemperature",
                MAX(CASE WHEN ar.metric_name = 'temperature' THEN ar.max_value END) AS "MaxTemperature",

                MAX(CASE WHEN ar.metric_name = 'humidity' THEN ar.avg_value END) AS "AvgHumidity",
                MAX(CASE WHEN ar.metric_name = 'pressure' THEN ar.avg_value END) AS "AvgPressure",
                MAX(CASE WHEN ar.metric_name = 'wind_speed' THEN ar.avg_value END) AS "AvgWindSpeed",
                MAX(CASE WHEN ar.metric_name = 'cloud_cover' THEN ar.avg_value END) AS "AvgCloudCover",

                MAX(CASE WHEN ar.metric_name = 'precipitation' THEN ar.sum_value END) AS "TotalPrecipitation"
            FROM cities c
            LEFT JOIN analytics_results ar ON ar.city_id = c.id
            WHERE ar.period_type = 'overall'
            GROUP BY c.name
            ORDER BY c.name;
            """;

        var result = await connection.QueryAsync<CityOverallStatistics>(sql);
        return result.ToList();
    }

    public async Task<List<MonthlyMetric>> GetMonthlyTemperatureAsync()
    {
        await using var connection = DatabaseConnectionFactory.CreateConnection();

        const string sql = """
            SELECT
                period_start AS "PeriodStart",
                AVG(avg_value) AS "Value"
            FROM analytics_results
            WHERE metric_name = 'temperature'
              AND period_type = 'month'
            GROUP BY period_start
            ORDER BY period_start;
            """;

        var result = await connection.QueryAsync<MonthlyMetric>(sql);
        return result.ToList();
    }

    public async Task<List<MonthlyMetric>> GetMonthlyPrecipitationAsync()
    {
        await using var connection = DatabaseConnectionFactory.CreateConnection();

        const string sql = """
            SELECT
                period_start AS "PeriodStart",
                SUM(sum_value) AS "Value"
            FROM analytics_results
            WHERE metric_name = 'precipitation'
              AND period_type = 'month'
            GROUP BY period_start
            ORDER BY period_start;
            """;

        var result = await connection.QueryAsync<MonthlyMetric>(sql);
        return result.ToList();
    }

    public async Task<List<AnomalyReportRow>> GetTopAnomaliesAsync(int limit = 50)
    {
        await using var connection = DatabaseConnectionFactory.CreateConnection();

        const string sql = """
            SELECT
                c.name AS "CityName",
                a.anomaly_type AS "AnomalyType",
                a.metric_name AS "MetricName",
                a.actual_value AS "ActualValue",
                a.expected_value AS "ExpectedValue",
                a.description AS "Description"
            FROM anomalies a
            JOIN cities c ON c.id = a.city_id
            ORDER BY a.id
            LIMIT @Limit;
            """;

        var result = await connection.QueryAsync<AnomalyReportRow>(sql, new { Limit = limit });
        return result.ToList();
    }

    public async Task<List<AnomalyCountByType>> GetAnomalyCountsByTypeAsync()
    {
        await using var connection = DatabaseConnectionFactory.CreateConnection();

        const string sql = """
            SELECT
                anomaly_type AS "AnomalyType",
                COUNT(*) AS "Count"
            FROM anomalies
            GROUP BY anomaly_type
            ORDER BY COUNT(*) DESC;
            """;

        var result = await connection.QueryAsync<AnomalyCountByType>(sql);
        return result.ToList();
    }

    public async Task<List<ForecastReportRow>> GetForecastsAsync()
    {
        await using var connection = DatabaseConnectionFactory.CreateConnection();

        const string sql = """
            SELECT
                c.name AS "CityName",
                f.metric_name AS "MetricName",
                f.forecast_date AS "ForecastDate",
                f.predicted_value AS "PredictedValue",
                f.lower_bound AS "LowerBound",
                f.upper_bound AS "UpperBound",
                f.method AS "Method"
            FROM forecasts f
            JOIN cities c ON c.id = f.city_id
            ORDER BY c.name, f.forecast_date, f.metric_name;
            """;

        var result = await connection.QueryAsync<ForecastReportRow>(sql);
        return result.ToList();
    }
}

public class ReportSummary
{
    public long CitiesCount { get; set; }
    public long WeatherRecordsCount { get; set; }
    public long AnalyticsResultsCount { get; set; }
    public long AnomaliesCount { get; set; }
    public long ForecastsCount { get; set; }
}

public class CityOverallStatistics
{
    public string CityName { get; set; } = string.Empty;

    public decimal? AvgTemperature { get; set; }
    public decimal? MinTemperature { get; set; }
    public decimal? MaxTemperature { get; set; }

    public decimal? AvgHumidity { get; set; }
    public decimal? AvgPressure { get; set; }
    public decimal? AvgWindSpeed { get; set; }
    public decimal? AvgCloudCover { get; set; }

    public decimal? TotalPrecipitation { get; set; }
}

public class MonthlyMetric
{
    public DateOnly PeriodStart { get; set; }
    public decimal? Value { get; set; }
}

public class AnomalyReportRow
{
    public string CityName { get; set; } = string.Empty;
    public string AnomalyType { get; set; } = string.Empty;
    public string MetricName { get; set; } = string.Empty;
    public decimal? ActualValue { get; set; }
    public decimal? ExpectedValue { get; set; }
    public string Description { get; set; } = string.Empty;
}

public class AnomalyCountByType
{
    public string AnomalyType { get; set; } = string.Empty;
    public long Count { get; set; }
}

public class ForecastReportRow
{
    public string CityName { get; set; } = string.Empty;
    public string MetricName { get; set; } = string.Empty;
    public DateOnly ForecastDate { get; set; }
    public decimal? PredictedValue { get; set; }
    public decimal? LowerBound { get; set; }
    public decimal? UpperBound { get; set; }
    public string Method { get; set; } = string.Empty;
}