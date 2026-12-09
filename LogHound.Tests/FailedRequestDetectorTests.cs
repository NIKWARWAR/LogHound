using LogHound.Core;
using Xunit;

namespace LogHound.Tests;

public class FailedRequestDetectorTests
{
    private static LogEntry Entry(string ip, DateTimeOffset time, int status) => new()
    {
        Ip = ip,
        Time = time,
        Method = "GET",
        Path = "/login",
        Status = status
    };

    [Fact]
    public void Detect_ExactThresholdWithinWindow_ReturnsFinding()
    {
        var baseTime = new DateTimeOffset(2026, 12, 9, 10, 0, 0, TimeSpan.Zero);
        var entries = new[]
        {
            Entry("10.0.0.1", baseTime, 401),
            Entry("10.0.0.1", baseTime.AddSeconds(20), 401),
            Entry("10.0.0.1", baseTime.AddSeconds(59), 401)
        };

        var detector = new FailedRequestDetector();
        var findings = detector.Detect(entries, new HashSet<int> { 401 }, threshold: 3, window: TimeSpan.FromMinutes(1));

        var finding = Assert.Single(findings);
        Assert.Equal("10.0.0.1", finding.Ip);
        Assert.Equal(3, finding.Count);
        Assert.Equal(baseTime, finding.First);
        Assert.Equal(baseTime.AddSeconds(59), finding.Last);
    }

    [Fact]
    public void Detect_OneLessThanThreshold_ReturnsEmpty()
    {
        var baseTime = new DateTimeOffset(2026, 12, 9, 10, 0, 0, TimeSpan.Zero);
        var entries = new[]
        {
            Entry("10.0.0.1", baseTime, 401),
            Entry("10.0.0.1", baseTime.AddSeconds(15), 401)
        };

        var detector = new FailedRequestDetector();
        var findings = detector.Detect(entries, new HashSet<int> { 401 }, threshold: 3, window: TimeSpan.FromMinutes(1));

        Assert.Empty(findings);
    }

    [Fact]
    public void Detect_ConsecutiveEntriesWiderThanWindow_ReturnsEmpty()
    {
        var baseTime = new DateTimeOffset(2026, 12, 9, 10, 0, 0, TimeSpan.Zero);
        var entries = new[]
        {
            Entry("10.0.0.1", baseTime, 401),
            Entry("10.0.0.1", baseTime.AddSeconds(40), 401),
            Entry("10.0.0.1", baseTime.AddSeconds(80), 401)
        };

        var detector = new FailedRequestDetector();
        var findings = detector.Detect(entries, new HashSet<int> { 401 }, threshold: 3, window: TimeSpan.FromMinutes(1));

        Assert.Empty(findings);
    }

    [Fact]
    public void Detect_TwoIpsOnlyOneExceedsThreshold_ReturnsOnlyAttackingIp()
    {
        var baseTime = new DateTimeOffset(2026, 12, 9, 10, 0, 0, TimeSpan.Zero);
        var entries = new[]
        {
            Entry("10.0.0.1", baseTime, 401),
            Entry("10.0.0.2", baseTime.AddSeconds(5), 401),
            Entry("10.0.0.1", baseTime.AddSeconds(10), 401),
            Entry("10.0.0.2", baseTime.AddSeconds(15), 401),
            Entry("10.0.0.1", baseTime.AddSeconds(20), 401)
        };

        var detector = new FailedRequestDetector();
        var findings = detector.Detect(entries, new HashSet<int> { 401 }, threshold: 3, window: TimeSpan.FromMinutes(1));

        var finding = Assert.Single(findings);
        Assert.Equal("10.0.0.1", finding.Ip);
        Assert.Equal(3, finding.Count);
    }

    [Fact]
    public void Detect_UnsortedTimestamps_OrdersByTimeAndFindsWindow()
    {
        var baseTime = new DateTimeOffset(2026, 12, 9, 10, 0, 0, TimeSpan.Zero);
        var entries = new[]
        {
            Entry("10.0.0.1", baseTime.AddSeconds(45), 401),
            Entry("10.0.0.1", baseTime, 401),
            Entry("10.0.0.1", baseTime.AddSeconds(20), 401),
            Entry("10.0.0.1", baseTime.AddMinutes(5), 401)
        };

        var detector = new FailedRequestDetector();
        var findings = detector.Detect(entries, new HashSet<int> { 401 }, threshold: 3, window: TimeSpan.FromMinutes(1));

        var finding = Assert.Single(findings);
        Assert.Equal("10.0.0.1", finding.Ip);
        Assert.Equal(3, finding.Count);
        Assert.Equal(baseTime, finding.First);
        Assert.Equal(baseTime.AddSeconds(45), finding.Last);
    }

    [Fact]
    public void Detect_CodeSet401And403CountsBoth_WhileOnly401CountsOnly401()
    {
        var baseTime = new DateTimeOffset(2026, 12, 9, 10, 0, 0, TimeSpan.Zero);
        var entries = new[]
        {
            Entry("10.0.0.1", baseTime, 401),
            Entry("10.0.0.1", baseTime.AddSeconds(10), 403),
            Entry("10.0.0.1", baseTime.AddSeconds(20), 401)
        };

        var detector = new FailedRequestDetector();

        var withBothCodes = detector.Detect(
            entries,
            new HashSet<int> { 401, 403 },
            threshold: 3,
            window: TimeSpan.FromMinutes(1));

        var only401 = detector.Detect(
            entries,
            new HashSet<int> { 401 },
            threshold: 3,
            window: TimeSpan.FromMinutes(1));

        var finding = Assert.Single(withBothCodes);
        Assert.Equal("10.0.0.1", finding.Ip);
        Assert.Equal(3, finding.Count);
        Assert.Empty(only401);
    }
}