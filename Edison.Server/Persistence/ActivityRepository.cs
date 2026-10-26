using Edison.Common.Models;
using Edison.Server.Persistence.Interfaces;
using MySqlConnector;

namespace Edison.Server.Persistence;

public class ActivityRepository : IActivityRepository
{
    private readonly DatabaseConnection _db;

    public ActivityRepository(DatabaseConnection db)
    {
        _db = db;
    }

    public void Add(ActivityDto activity)
    {
        using MySqlConnection conn = _db.Open();
        using MySqlCommand cmd = conn.CreateCommand();
        cmd.CommandText =
            "INSERT INTO Historial (Username, ActivityType, Timestamp, Detail) " +
            "VALUES (@username, @type, @timestamp, @detail)";
        cmd.Parameters.AddWithValue("@username", activity.Username);
        cmd.Parameters.AddWithValue("@type", activity.ActivityType);
        cmd.Parameters.AddWithValue("@timestamp", activity.Timestamp);
        cmd.Parameters.AddWithValue("@detail", activity.Detail);
        cmd.ExecuteNonQuery();
    }

    public IReadOnlyList<ActivityDto> GetByUsername(string username)
    {
        using MySqlConnection conn = _db.Open();
        using MySqlCommand cmd = conn.CreateCommand();
        cmd.CommandText =
            "SELECT Username, ActivityType, Timestamp, Detail " +
            "FROM Historial WHERE Username = @username ORDER BY Timestamp DESC";
        cmd.Parameters.AddWithValue("@username", username);
        using MySqlDataReader reader = cmd.ExecuteReader();
        var result = new List<ActivityDto>();
        while (reader.Read())
        {
            result.Add(new ActivityDto
            {
                Username = reader.GetString("Username"),
                ActivityType =  reader.GetString("ActivityType"),
                Timestamp =  reader.GetDateTime("Timestamp"),
                Detail =  reader.GetString("Detail")
            });
        }
        return result.AsReadOnly();
    }
}
