using Dapper;
using WeatherAnalytics.Models;

namespace WeatherAnalytics.Database;

public class DataLoadLogRepository
{
    public async Task AddAsync(DataLoadLog log)
    {
        await using var connection = DatabaseConnectionFactory.CreateConnection();

        const string sql = """
                           INSERT INTO data_load_logs
                           (
                               source_name,
                               city_id,
                               start_date,
                               end_date,
                               status,
                               message
                           )
                           VALUES
                           (
                               @SourceName,
                               @CityId,
                               @StartDate,
                               @EndDate,
                               @Status,
                               @Message
                           );
                           """;

        await connection.ExecuteAsync(sql, log);
    }
}