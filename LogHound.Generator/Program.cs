using System.Globalization;
using System.Text;

try
{
    if (!TryParseArgs(args, out var outputPath, out var lineCount, out var seed, out var errorMessage))
    {
        Console.Error.WriteLine($"Ошибка: {errorMessage}");
        Console.Error.WriteLine("Пример: dotnet run --project .\\LogHound.Generator -- .\\generated.log 200 42");
        return 1;
    }

    var rng = seed.HasValue ? new Random(seed.Value) : Random.Shared;

    // Пул из 25 IP-адресов (в диапазоне 20-30)
    var ipPool = Enumerable.Range(1, 25)
        .Select(i => $"10.0.1.{i}")
        .ToArray();

    var methods = new[] { "GET", "POST", "PUT", "DELETE" };
    var paths = new[] { "/", "/login", "/api/orders", "/api/users", "/health", "/metrics", "/settings" };
    var otherStatuses = new[] { 200, 200, 200, 200, 200, 200, 201, 204, 400, 401, 403, 404, 500 };

    var currentTime = new DateTimeOffset(2026, 12, 9, 12, 0, 0, TimeSpan.FromHours(3));
    var lines = new List<string>(lineCount);

    // Гарантированная серия из >= 8 ответов 401 с одного IP в пределах 10 секунд
    var attackIp = ipPool[rng.Next(ipPool.Length)];
    var burstCount = Math.Min(lineCount, rng.Next(8, 12));
    var maxStartIndex = Math.Max(0, lineCount - burstCount);
    var burstStartIndex = rng.Next(0, maxStartIndex + 1);
    var burstEndIndex = burstStartIndex + burstCount - 1;

    DateTimeOffset? burstStartTime = null;

    for (var i = 0; i < lineCount; i++)
    {
        if (i == 0)
        {
            // Начальная метка времени
        }
        else if (i > burstStartIndex && i <= burstEndIndex && burstStartTime.HasValue)
        {
            var maxAllowedOffset = burstStartTime.Value.AddSeconds(9);
            var nextCandidate = currentTime.AddSeconds(rng.Next(0, 2));
            currentTime = nextCandidate <= maxAllowedOffset ? nextCandidate : maxAllowedOffset;
        }
        else
        {
            currentTime = currentTime.AddSeconds(rng.Next(1, 15));
        }

        if (i == burstStartIndex)
        {
            burstStartTime = currentTime;
        }

        string ip;
        int status;
        string method;
        string path;

        if (i >= burstStartIndex && i <= burstEndIndex)
        {
            ip = attackIp;
            status = 401;
            method = "POST";
            path = "/login";
        }
        else
        {
            ip = ipPool[rng.Next(ipPool.Length)];
            status = otherStatuses[rng.Next(otherStatuses.Length)];
            method = methods[rng.Next(methods.Length)];
            path = paths[rng.Next(paths.Length)];
        }

        lines.Add(FormatLogLine(ip, currentTime, method, path, status));
    }

    var directory = Path.GetDirectoryName(outputPath);
    if (!string.IsNullOrEmpty(directory))
    {
        Directory.CreateDirectory(directory);
    }

    File.WriteAllLines(outputPath, lines, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
    Console.WriteLine($"Сгенерировано строк: {lines.Count} -> {outputPath}");
    return 0;
}
catch (Exception ex)
{
    Console.Error.WriteLine($"Ошибка при генерации файла лога: {ex.Message}");
    return 1;
}

static string FormatLogLine(string ip, DateTimeOffset time, string method, string path, int status)
{
    var timestamp = time.ToString("dd/MMM/yyyy:HH:mm:ss zzz", CultureInfo.InvariantCulture);
    return $"{ip} - - [{timestamp}] \"{method} {path} HTTP/1.1\" {status} 0";
}

static bool TryParseArgs(
    string[] args,
    out string outputPath,
    out int lineCount,
    out int? seed,
    out string errorMessage)
{
    outputPath = string.Empty;
    lineCount = 100;
    seed = null;
    errorMessage = string.Empty;

    var positional = new List<string>();

    for (var i = 0; i < args.Length; i++)
    {
        var arg = args[i];
        switch (arg)
        {
            case "--output":
            case "-o":
                if (i + 1 >= args.Length)
                {
                    errorMessage = $"не указано значение для {arg}";
                    return false;
                }
                outputPath = args[++i];
                break;

            case "--lines":
            case "-n":
                if (i + 1 >= args.Length ||
                    !int.TryParse(args[++i], NumberStyles.Integer, CultureInfo.InvariantCulture, out lineCount) ||
                    lineCount < 8)
                {
                    errorMessage = $"некорректное число строк для {arg} (ожидается целое число >= 8)";
                    return false;
                }
                break;

            case "--seed":
            case "-s":
                if (i + 1 >= args.Length ||
                    !int.TryParse(args[++i], NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsedSeed))
                {
                    errorMessage = $"некорректное значение seed для {arg}";
                    return false;
                }
                seed = parsedSeed;
                break;

            default:
                if (arg.StartsWith("--", StringComparison.Ordinal))
                {
                    errorMessage = $"неизвестный параметр: {arg}";
                    return false;
                }
                positional.Add(arg);
                break;
        }
    }

    if (string.IsNullOrWhiteSpace(outputPath))
    {
        if (positional.Count == 0 || string.IsNullOrWhiteSpace(positional[0]))
        {
            errorMessage = "не указан путь к файлу";
            return false;
        }
        outputPath = positional[0];
        positional.RemoveAt(0);
    }

    if (positional.Count >= 1)
    {
        if (!int.TryParse(positional[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out lineCount) ||
            lineCount < 8)
        {
            errorMessage = "число строк должно быть целым числом не меньше 8";
            return false;
        }
    }

    if (positional.Count >= 2)
    {
        if (!int.TryParse(positional[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsedSeed))
        {
            errorMessage = "seed должен быть целым числом";
            return false;
        }
        seed = parsedSeed;
    }

    if (positional.Count > 2)
    {
        errorMessage = $"лишний аргумент: {positional[2]}";
        return false;
    }

    return true;
}