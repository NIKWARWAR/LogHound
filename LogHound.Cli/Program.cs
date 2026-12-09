using LogHound.Core;

try
{
    if (args.Length == 0 || string.IsNullOrWhiteSpace(args[0]))
    {
        Console.Error.WriteLine("Ошибка: не передан путь к файлу лога.");
        return 1;
    }

    var filePath = args[0];
    if (!File.Exists(filePath))
    {
        Console.Error.WriteLine($"Ошибка: файл не найден: {filePath}");
        return 1;
    }

    var totalLines = 0;
    var parsedLines = 0;
    var failedLines = 0;

    foreach (var line in File.ReadLines(filePath))
    {
        totalLines++;
        var entry = LogParser.Parse(line);
        if (entry is not null)
        {
            parsedLines++;
        }
        else
        {
            failedLines++;
        }
    }

    Console.WriteLine($"Всего строк: {totalLines}");
    Console.WriteLine($"Разобрано: {parsedLines}");
    Console.WriteLine($"Не разобрано: {failedLines}");

    return 0;
}
catch (Exception ex)
{
    Console.Error.WriteLine($"Ошибка при чтении файла: {ex.Message}");
    return 1;
}