using LogHound.Core;

namespace LogHound.Tests;

public class LogParserTests
{
    [Theory]
    [InlineData(
        @"192.168.1.15 - - [01/Dec/2026:10:15:32 +0300] ""GET /api/users HTTP/1.1"" 200 1024",
        "192.168.1.15", "GET", "/api/users", 200, "2026-12-01T10:15:32+03:00")]
    [InlineData(
        @"10.0.0.5 - - [02/Dec/2026:23:59:59 -0500] ""POST /login HTTP/1.1"" 401 128",
        "10.0.0.5", "POST", "/login", 401, "2026-12-02T23:59:59-05:00")]
    [InlineData(
        @"127.0.0.1 - - [15/Jan/2026:00:00:00 +0000] ""DELETE /items/42 HTTP/2.0"" 404 0",
        "127.0.0.1", "DELETE", "/items/42", 404, "2026-01-15T00:00:00+00:00")]
    public void Parse_ValidLine_ReturnsPopulatedEntry(
        string line, string ip, string method, string path, int status, string time)
    {
        var entry = LogParser.Parse(line);

        Assert.NotNull(entry);
        Assert.Equal(ip, entry.Ip);
        Assert.Equal(method, entry.Method);
        Assert.Equal(path, entry.Path);
        Assert.Equal(status, entry.Status);
        Assert.Equal(DateTimeOffset.Parse(time), entry.Time);
        Assert.Equal(DateTimeOffset.Parse(time).Offset, entry.Time.Offset);
    }

    [Fact]
    public void Parse_EmptyString_ReturnsNull()
    {
        Assert.Null(LogParser.Parse(string.Empty));
    }

    [Theory]
    [InlineData("какая-то левая строка")]
    [InlineData("Hello, world!")]
    [InlineData(@"{""level"":""info"",""msg"":""not an access log""}")]
    public void Parse_ArbitraryText_ReturnsNull(string line)
    {
        Assert.Null(LogParser.Parse(line));
    }

    [Theory]
    [InlineData(@"192.168.1.15 - - [01/Dec/2026:10:15:32")]
    [InlineData(@"192.168.1.15 - - [01/Dec/2026:10:15:32 +0300] ""GET /api/users")]
    [InlineData(@"192.168.1.15 - - [01/Dec/2026:10:15:32 +0300] ""GET /api/users HTTP/1.1"" 200")]
    public void Parse_TruncatedLine_ReturnsNull(string line)
    {
        Assert.Null(LogParser.Parse(line));
    }
}
