using System.Globalization;
using System.Text;
using System.Text.Json;
using LogHound.Core;

try
{
    var codes = new HashSet<int> { 401 };
    var threshold = 5;
    var windowSeconds = 60;
    string? filePath = null;
    string? reportPath = null;
    var outputFormat = "text";

    for (var i = 0; i < args.Length; i++)
    {
        var arg = args[i];

        switch (arg)
        {
            case "--codes":
                if (!TryGetNextValue(args, ref i, out var codesRaw) || !TryParseCodes(codesRaw, out codes))
                {
                    Console.Error.WriteLine("Ошибка: некорректное значение для --codes (ожидаются числа через запятую, например 401,403).");
                    return 1;
                }
                break;

            case "--threshold":
                if (!TryGetNextValue(args, ref i, out var thresholdRaw) ||
                    !int.TryParse(thresholdRaw, NumberStyles.Integer, CultureInfo.InvariantCulture, out threshold) ||
                    threshold < 1)
                {
                    Console.Error.WriteLine("Ошибка: некорректное значение для --threshold (ожидается целое число >= 1).");
                    return 1;
                }
                break;

            case "--window":
                if (!TryGetNextValue(args, ref i, out var windowRaw) ||
                    !int.TryParse(windowRaw, NumberStyles.Integer, CultureInfo.InvariantCulture, out windowSeconds) ||
                    windowSeconds < 0)
                {
                    Console.Error.WriteLine("Ошибка: некорректное значение для --window (ожидается целое число секунд >= 0).");
                    return 1;
                }
                break;

            case "--format":
                if (!TryGetNextValue(args, ref i, out outputFormat) ||
                    (outputFormat != "text" && outputFormat != "json"))
                {
                    Console.Error.WriteLine("Ошибка: неизвестный формат вывода. Допустимые значения: text, json.");
                    return 1;
                }
                break;

            case "--report":
                if (!TryGetNextValue(args, ref i, out reportPath))
                {
                    Console.Error.WriteLine("Ошибка: не указан путь для параметра --report.");
                    return 1;
                }
                break;

            default:
                if (arg.StartsWith("--", StringComparison.Ordinal))
                {
                    Console.Error.WriteLine($"Ошибка: неизвестный параметр: {arg}");
                    return 1;
                }

                if (filePath is not null)
                {
                    Console.Error.WriteLine($"Ошибка: лишний аргумент: {arg}");
                    return 1;
                }

                filePath = arg;
                break;
        }
    }

    if (string.IsNullOrWhiteSpace(filePath))
    {
        Console.Error.WriteLine("Ошибка: не передан путь к файлу лога.");
        return 1;
    }

    if (!File.Exists(filePath))
    {
        Console.Error.WriteLine($"Ошибка: файл не найден: {filePath}");
        return 1;
    }

    var totalLines = 0;
    var parsedLines = 0;
    var failedLines = 0;
    var entries = new List<LogEntry>();

    foreach (var line in File.ReadLines(filePath))
    {
        totalLines++;
        var entry = LogParser.Parse(line);
        if (entry is not null)
        {
            parsedLines++;
            entries.Add(entry);
        }
        else
        {
            failedLines++;
        }
    }

    var detector = new FailedRequestDetector();
    var findings = detector.Detect(entries, codes, threshold, TimeSpan.FromSeconds(windowSeconds));

    if (outputFormat == "json")
    {
        var jsonFindings = findings.Select(finding => new
        {
            ip = finding.Ip,
            count = finding.Count,
            first = finding.First,
            last = finding.Last
        });

        Console.WriteLine(JsonSerializer.Serialize(jsonFindings));
    }
    else
    {
        Console.WriteLine($"Всего строк: {totalLines}");
        Console.WriteLine($"Разобрано: {parsedLines}");
        Console.WriteLine($"Не разобрано: {failedLines}");
        Console.WriteLine($"Найдено срабатываний: {findings.Count}");

        foreach (var finding in findings)
        {
            Console.WriteLine(
                $"{finding.Ip} | count={finding.Count} | first={finding.First:O} | last={finding.Last:O}");
        }
    }

    if (reportPath is not null)
    {
        if (!TryWriteCsvReport(reportPath, findings, out var reportError))
        {
            Console.Error.WriteLine($"Ошибка записи отчёта в '{reportPath}': {reportError}");
            return 1;
        }
    }

    return 0;
}
catch (Exception ex)
{
    Console.Error.WriteLine($"Ошибка при чтении файла: {ex.Message}");
    return 1;
}

static bool TryGetNextValue(string[] args, ref int index, out string value)
{
    if (index + 1 >= args.Length)
    {
        value = string.Empty;
        return false;
    }

    index++;
    value = args[index];
    return !string.IsNullOrWhiteSpace(value);
}

static bool TryParseCodes(string raw, out HashSet<int> parsedCodes)
{
    parsedCodes = new HashSet<int>();
    var parts = raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    if (parts.Length == 0)
    {
        return false;
    }

    foreach (var part in parts)
    {
        if (!int.TryParse(part, NumberStyles.Integer, CultureInfo.InvariantCulture, out var code))
        {
            return false;
        }

        parsedCodes.Add(code);
    }

    return parsedCodes.Count > 0;
}

static bool TryWriteCsvReport(string reportPath, IReadOnlyList<Finding> findings, out string errorMessage)
{
    try
    {
        var directory = Path.GetDirectoryName(reportPath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var sb = new StringBuilder();
        sb.AppendLine("ip,count,first,last");

        foreach (var finding in findings)
        {
            var ipCsv = EscapeCsv(finding.Ip);
            var countCsv = finding.Count.ToString(CultureInfo.InvariantCulture);
            var firstCsv = EscapeCsv(finding.First.ToString("O", CultureInfo.InvariantCulture));
            var lastCsv = EscapeCsv(finding.Last.ToString("O", CultureInfo.InvariantCulture));

            sb.Append(ipCsv).Append(',')
              .Append(countCsv).Append(',')
              .Append(firstCsv).Append(',')
              .AppendLine(lastCsv);
        }

        File.WriteAllText(reportPath, sb.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        errorMessage = string.Empty;
        return true;
    }
    catch (Exception ex)
    {
        errorMessage = ex.Message;
        return false;
    }
}

static string EscapeCsv(string value)
{
    if (value.Contains(',') || value.Contains('"') || value.Contains('\n') || value.Contains('\r'))
    {
        return $"\"{value.Replace("\"", "\"\"")}\"";
    }

    return value;
}