using System.Globalization;
using System.Text.RegularExpressions;

namespace LogHound.Core;

public static class LogParser
{
    private static readonly Regex LogLineRegex = new(
        @"^(?<ip>\S+)\s+-\s+-\s+\[(?<date>[^\]]+)\]\s+""(?<method>\S+)\s+(?<path>\S+)\s+[^""]+""\s+(?<status>\d{3})\s+\S+\s*$",
        RegexOptions.Compiled
    );

    private const string DateFormat = "dd/MMM/yyyy:HH:mm:ss zzz";

    public static LogEntry? Parse(string line)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(line))
                return null;

            var match = LogLineRegex.Match(line.Trim());
            if (!match.Success)
                return null;

            var dateRaw = match.Groups["date"].Value;
            if (!DateTimeOffset.TryParseExact(
                    dateRaw,
                    DateFormat,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out var parsedTime))
            {
                return null;
            }

            if (!int.TryParse(
                    match.Groups["status"].Value,
                    NumberStyles.None,
                    CultureInfo.InvariantCulture,
                    out var statusCode))
            {
                return null;
            }

            return new LogEntry
            {
                Ip = match.Groups["ip"].Value,
                Time = parsedTime,
                Method = match.Groups["method"].Value,
                Path = match.Groups["path"].Value,
                Status = statusCode
            };
        }
        catch
        {
            return null;
        }
    }
}