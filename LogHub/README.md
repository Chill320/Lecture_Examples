# LogHub

[![LogHub CI](https://github.com/Chill320/Lecture_Examples/actions/workflows/loghub.yml/badge.svg?branch=feature%2F%D0%BB%D1%80-4)](https://github.com/Chill320/Lecture_Examples/actions/workflows/loghub.yml) · [Отчёт ЛР № 4](../docs/ЛР4.md)

Вариант 5 обрабатывает W3C Extended Log. Для демонстрации нужны .NET SDK 10 и команды из папки `LogHub`:

```sh
dotnet build --no-incremental -warnaserror
dotnet test
dotnet run --project LogHub -- samples/w3c.log samples/w3c-console.config
dotnet run --project LogHub -- samples/w3c.log samples/w3c-sqlite.config
dotnet run --project LogHub -- samples/legacy.log
```

Директива `#Fields:` задаёт имена и порядок колонок для следующих строк. Для записи обязательны `date`, `time`, `cs-method`, `cs-uri-stem` и `sc-status`. Остальные колонки сохраняются в SQLite в `fields_json`. Метаданные начинаются с `#` и не участвуют в счётчиках. В примере 56 корректных и 4 ошибочные записи.

Для режима совместимости используется формат `дата|уровень|сообщение` и файл `loghub.config`, если он есть. По умолчанию активны `sink=console`, `minSeverity=Info`, `format=plain`. Укажите отдельный конфигурационный файл последним аргументом, чтобы выбрать параметры запуска.

## Добавление приёмника

Добавьте один файл C# с реализацией `ILogSink` и общедоступной реализацией `ILogSinkFactory` с открытым конструктором без параметров. `SinkRegistry` обнаружит фабрику, а выбор приёмника выполняется по `sink=<имя>` в конфигурации. Если приёмник реализует `IDisposable`, точка входа закроет его после работы.
