namespace LogHound.Core;

public class LogEntry
{
    public string Ip = string.Empty;
    public DateTimeOffset Time;
    public string Method = string.Empty;
    public string Path = string.Empty;
    public int Status;
}