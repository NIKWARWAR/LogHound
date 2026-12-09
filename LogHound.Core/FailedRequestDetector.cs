namespace LogHound.Core;

public sealed class FailedRequestDetector
{
    public IReadOnlyList<Finding> Detect(
        IEnumerable<LogEntry> entries,
        ISet<int> codes,
        int threshold,
        TimeSpan window)
    {
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentNullException.ThrowIfNull(codes);

        if (threshold < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(threshold),
                threshold,
                "Threshold must be greater than or equal to 1.");
        }

        if (window < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(
                nameof(window),
                window,
                "Window cannot be negative.");
        }

        if (codes.Count == 0)
        {
            return Array.Empty<Finding>();
        }

        var findings = new List<Finding>();

        var groupedByIp = entries
            .Where(entry => entry is not null && codes.Contains(entry.Status))
            .GroupBy(entry => entry.Ip);

        foreach (var group in groupedByIp)
        {
            var ordered = group
                .OrderBy(entry => entry.Time)
                .ToList();

            var left = 0;

            for (var right = 0; right < ordered.Count; right++)
            {
                while (ordered[right].Time - ordered[left].Time > window)
                {
                    left++;
                }

                var currentCount = right - left + 1;
                if (currentCount >= threshold)
                {
                    findings.Add(new Finding
                    {
                        Ip = group.Key,
                        Count = currentCount,
                        First = ordered[left].Time,
                        Last = ordered[right].Time
                    });

                    break;
                }
            }
        }

        return findings;
    }
}