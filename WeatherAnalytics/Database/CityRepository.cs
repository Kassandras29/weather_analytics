using Dapper;
using WeatherAnalytics.Models;

namespace WeatherAnalytics.Database;

public class CityRepository
{
    public async Task<List<City>> GetAllAsync()
    {
        await using var connection = DatabaseConnectionFactory.CreateConnection();

        var cities = await connection.QueryAsync<City>(
            """
            SELECT
                id,
                name,
                latitude,
                longitude
            FROM cities
            ORDER BY id;
            """
        );

        return cities.ToList();
    }
}