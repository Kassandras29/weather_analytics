using Npgsql;

namespace WeatherAnalytics.Database;

public static class DatabaseConnectionFactory
{
    public static NpgsqlConnection CreateConnection()
    {
        var fullConnectionString = Environment.GetEnvironmentVariable("WEATHER_DB_CONNECTION_STRING");

        if (!string.IsNullOrWhiteSpace(fullConnectionString))
        {
            return new NpgsqlConnection(fullConnectionString);
        }

        var host = Environment.GetEnvironmentVariable("Host") ?? "localhost";
        var port = Environment.GetEnvironmentVariable("Port") ?? "5432";
        var database = Environment.GetEnvironmentVariable("Database") ?? "weather_data";
        var username = Environment.GetEnvironmentVariable("Username") ?? "postgres";
        var password = Environment.GetEnvironmentVariable("Password");

        if (string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException(
                "Не задан пароль PostgreSQL. " +
                "Добавьте переменную окружения Password в настройках запуска Rider.");
        }

        var connectionString =
            $"Host={host};Port={port};Database={database};Username={username};Password={password}";

        return new NpgsqlConnection(connectionString);
    }
}