using Edison.Common.Models;
using Edison.Server.Persistence.Interfaces;
using MySqlConnector;

namespace Edison.Server.Persistence;

public class UserRepository : IUserRepository
{
    private readonly DatabaseConnection _db;

    public UserRepository(DatabaseConnection db)
    {
        _db = db;
    }

    public async Task AddAsync(UserDto user)
    {
        await using MySqlConnection conn = await _db.OpenAsync();
        await using MySqlCommand cmd = conn.CreateCommand();
        cmd.CommandText =
            "INSERT INTO Usuarios (Username, Password) VALUES (@username, @password)";
        cmd.Parameters.AddWithValue("@username", user.Username);
        cmd.Parameters.AddWithValue("@password", user.Password);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<UserDto?> GetByUsernameAsync(string username)
    {
        await using MySqlConnection conn = await _db.OpenAsync();
        await using MySqlCommand cmd = conn.CreateCommand();
        cmd.CommandText =
            "SELECT Username, Password FROM Usuarios WHERE Username = @username";
        cmd.Parameters.AddWithValue("@username", username);
        await using MySqlDataReader reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
            return null;
        return new UserDto
        {
            Username = reader.GetString("Username"),
            Password = reader.GetString("Password")
        };
    }

    public async Task<bool> ExistsAsync(string username)
    {
        await using MySqlConnection conn = await _db.OpenAsync();
        await using MySqlCommand cmd = conn.CreateCommand();
        cmd.CommandText =
            "SELECT EXISTS(SELECT 1 FROM Usuarios WHERE Username = @username)";
        cmd.Parameters.AddWithValue("@username", username);
        return Convert.ToInt32(await cmd.ExecuteScalarAsync()) == 1;
    }
}
