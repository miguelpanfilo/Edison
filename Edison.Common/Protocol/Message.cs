namespace Edison.Common.Protocol;

public class Message
{
    public string Header { get; set; } = string.Empty;
    public CommandCode Cmd { get; set; }
    public int DataLength { get; set; }
    public string Data { get; set; } = string.Empty;
}
