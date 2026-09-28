namespace Edison.Common.Models;

public class ActivityDto
{
    public string Username { get; set; } = string.Empty;
    public string ActivityType { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
    public string Detail { get; set; } = string.Empty;
}
