### Роли в команде
- Ярошенко Даниил - кодер - пишет код для тех или иных задач. НЕ заливает коммиты на основную ветку напрямую. Вместо этого открывает новую ветку под каждую задачу, после чего создаёт Pull Request для влития изменений в основную ветку.
- Лущин Никита - тестер - пишет тестовые сценарии для проверки корректной работы программы. НЕ заливает коммиты на основную ветку напрямую. Вместо этого открывает новую ветку под каждую задачу, после чего создаёт Pull Request для влития изменений в основную ветку.
- Устьян Давид - ревьюер - проверяет открытые кодером и тестером Pull Request'ы на наличие ошибок, оставляет комментарии по коду.

### Как запустить

```bash
dotnet build
dotnet test
dotnet run --project LogHound.Cli -- .\access.log
Запись отчёта с находками:
dotnet run --project .\LogHound.Cli -- .\access.log --codes 401,403 --threshold 5 --window 60 --report .\report.csv
Get-Content .\report.csv
Отчёт при отсутствии находок:
dotnet run --project .\LogHound.Cli -- .\access.log --codes 401,403 --threshold 999 --window 60 --report .\empty_report.csv
Get-Content .\empty_report.csv
Ошибка записи (например, путь к существующей папке):
dotnet run --project .\LogHound.Cli -- .\access.log --report .\
$LASTEXITCODE
```

### Формат вывода

По умолчанию результаты выводятся в текстовом формате. Для JSON используйте:

```bash
dotnet run --project LogHound.Cli -- .\\access.log --format json
```

JSON-режим выводит в стандартный поток только массив находок. CSV-отчёт можно создавать независимо от формата вывода:

```bash
dotnet run --project LogHound.Cli -- .\\access.log --format json --report .\\report.csv
```

Допустимые значения `--format`: `text` и `json`.
