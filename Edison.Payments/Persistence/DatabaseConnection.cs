using MySqlConnector;

namespace Edison.Payments.Persistence;

public class DatabaseConnection
{
    private readonly string _connectionString;

    public DatabaseConnection(string connectionString)
    {
        _connectionString = connectionString;
    }

    public async Task<MySqlConnection> OpenAsync()
    {
        MySqlConnection connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        return connection;
    }
}
