using MySqlConnector;

namespace Edison.Server.Persistence;

public class DatabaseConnection
{
    private readonly string _connectionString;

    public DatabaseConnection(string connectionString)
    {
        _connectionString = connectionString;
    }

    public MySqlConnection Open()
    {
        MySqlConnection connection = new MySqlConnection(_connectionString);
        connection.Open();
        return connection;
    }
    
    public async Task<MySqlConnection> OpenAsync()
    {
        MySqlConnection connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        return connection;
    }
}
