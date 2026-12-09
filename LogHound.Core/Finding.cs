namespace LogHound.Core;

public sealed class Finding
{
    public string Ip { get; set; } = string.Empty;
    public int Count { get; set; }
    public DateTimeOffset First { get; set; }
    public DateTimeOffset Last { get; set; }
}