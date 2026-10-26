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

    public void Add(UserDto user)
    {
        using MySqlConnection conn = _db.Open();
        using MySqlCommand cmd = conn.CreateCommand();
        cmd.CommandText =
            "INSERT INTO Usuarios (Username, Password) VALUES (@username, @password)";
        cmd.Parameters.AddWithValue("@username", user.Username);
        cmd.Parameters.AddWithValue("@password", user.Password);
        cmd.ExecuteNonQuery();
    }

    public UserDto? GetByUsername(string username)
    {
        using MySqlConnection conn = _db.Open();
        using MySqlCommand cmd = conn.CreateCommand();
        cmd.CommandText =
            "SELECT Username, Password FROM Usuarios WHERE Username = @username";
        cmd.Parameters.AddWithValue("@username", username);
        using MySqlDataReader reader = cmd.ExecuteReader();
        if (!reader.Read())
            return null;
        return new UserDto
        {
            Username = reader.GetString("Username"),
            Password = reader.GetString("Password")
        };
    }

    public bool Exists(string username)
    {
        using MySqlConnection conn = _db.Open();
        using MySqlCommand cmd = conn.CreateCommand();
        cmd.CommandText =
            "SELECT EXISTS(SELECT 1 FROM Usuarios WHERE Username = @username)";
        cmd.Parameters.AddWithValue("@username", username);
        return Convert.ToInt32(cmd.ExecuteScalar()) == 1;
    }
}
