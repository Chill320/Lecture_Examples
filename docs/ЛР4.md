# Лабораторная работа 4. Git, среда и SOLID

**Студент:** Пугачев Тимофей, БИСО-01-24

**Вариант:** 5 — W3C Extended Log, приёмники SQLite и консоль, динамический набор колонок

**Репозиторий:** [Chill320/Lecture_Examples](https://github.com/Chill320/Lecture_Examples)

**Pull Request:** [№ 4, `feature/лр-4` → `develop`](https://github.com/Chill320/Lecture_Examples/pull/4)

---

## Задача

Настроить сдачу LogHub через GitHub, подготовить решение для .NET 10 и запускать сборку и тесты при обновлении веток. Разобрать пример из учебного репозитория, разделить обязанности `LogProcessingModule` и проверить на одном входном файле, что рефакторинг сохраняет вывод. Для варианта 5 реализовать разбор W3C Extended Log со сменой колонок и запись в консоль и SQLite.

## Репозиторий и среда

- `origin` указывает на публичный форк `Chill320/Lecture_Examples`. `upstream` указывает на `clgray/Lecture_Examples`, его исходная ветка называется `master`. В форке ветка `develop` задана по умолчанию, для `main` включена защита с обязательным Pull Request.
- Каркас и CI внесены через [PR № 1](https://github.com/Chill320/Lecture_Examples/pull/1), разбор учебного паттерна через [PR № 2](https://github.com/Chill320/Lecture_Examples/pull/2). Обе ветки слиты в `develop`. [PR № 3](https://github.com/Chill320/Lecture_Examples/pull/3) перенёс каркас в `main` для [релиза `v0.1.0`](https://github.com/Chill320/Lecture_Examples/releases/tag/v0.1.0). PR № 4 оставлен открытым для проверки.
- На .NET SDK 10.0.404 выполнена сборка `DesignPatterns.sln` и запущены учебные команды `dotnet run --project Implementation -- --list`, `abstract-factory` и `god-object` из `DesignPatterns`. У решения [LogHub](../LogHub/LogHub.slnx) два проекта, `LogHub` и `LogHub.Tests`.
- [LogHub CI](../.github/workflows/loghub.yml) выполняет сборку с предупреждениями как ошибками и тесты на каждый push и Pull Request. Результаты текущей версии доступны в [проверках PR № 4](https://github.com/Chill320/Lecture_Examples/pull/4/checks).

## Диаграмма классов

### Учебный пример Abstract Factory

Демонстрация [HeroFactory.cs](../DesignPatterns/Implementation/Creational/AbstractFactory/HeroFactory.cs) показывает, как создать семейство согласованных объектов для героя. Оружие отвечает за атаку, а способ передвижения за движение. У воина меч и бег, у эльфа арбалет и полёт, у ударного героя арбалет и бег.

Метод `App.Run` выбирает конкретную фабрику и передаёт её в конструктор `Hero`. Герой запрашивает оружие и движение у одной фабрики. В полях остаются ссылки на абстрактные классы `Weapon` и `Movement`. Когда вызываются `Hero.Run` и `Hero.Hit`, конкретные экземпляры выполняют свои операции. Конструктор героя одинаков для всех трёх конфигураций, поэтому для четвёртой пары достаточно реализовать ещё одну фабрику и выбрать её в точке создания.

Отдельные фабричные методы тоже вынесли бы создание объектов из героя. Общий объект фабрики здесь закрепляет выбор обоих продуктов за одним семейством. Пример также показывает, что семейства могут переиспользовать один продукт. Арбалет входит в две разные комбинации.

Исходник [abstract-factory.puml](lab4/abstract-factory.puml).

```plantuml
@startuml
title Abstract Factory — семейства оснащения героя
skinparam classAttributeIconSize 0
class App
class Hero {
  +Run()
  +Hit()
}
abstract class HeroFactory {
  +CreateWeapon(): Weapon
  +CreateMovement(): Movement
}
abstract class Weapon {
  +Hit()
}
abstract class Movement {
  +Move()
}
class VoinFactory
class ElfFactory
class StrikeHeroFactory
class Sword
class Arbalet
class RunMovement
class FlyMovement
App ..> Hero : создаёт
App ..> HeroFactory : выбирает
Hero ..> HeroFactory : конструктор
Hero --> Weapon
Hero --> Movement
HeroFactory <|-- VoinFactory
HeroFactory <|-- ElfFactory
HeroFactory <|-- StrikeHeroFactory
Weapon <|-- Sword
Weapon <|-- Arbalet
Movement <|-- RunMovement
Movement <|-- FlyMovement
VoinFactory ..> Sword : создаёт
VoinFactory ..> RunMovement : создаёт
ElfFactory ..> Arbalet : создаёт
ElfFactory ..> FlyMovement : создаёт
StrikeHeroFactory ..> Arbalet : создаёт
StrikeHeroFactory ..> RunMovement : создаёт
@enduml
```

### До рефакторинга

Модуль напрямую открывает приёмники, читает файл и ведёт счётчики. Объявленный рядом интерфейс `ILogSink` модулем не используется. Исходник [before.puml](lab4/before.puml).

```plantuml
@startuml
title До рефакторинга
skinparam classAttributeIconSize 0
class LogProcessingModule {
  -_configPath : string
  -_config : Dictionary
  -_written : int
  -_skipped : int
  +Run(logPath)
  -LoadConfig()
  -OpenSinks()
  -ParseLine(line) : LogRecord
  -Format(record) : string
  -Write(record)
  -SeverityToInt(severity) : int
}
class LogRecord {
  +Date : DateTime
  +Severity : string
  +Message : string
}
class FakeDbConnection {
  +Open()
  +Execute(sql, date, severity, text)
  +Close()
}
interface ILogSink {
  +Write(text)
  +Flush()
  +BeginTransaction()
  +Commit()
  +Rollback()
  +Rotate()
  +GetFileSize() : long
  +SetConsoleColor(color)
}
class File <<.NET>>
class StreamWriter <<.NET>>
class Console <<.NET>>
LogProcessingModule ..> LogRecord : разбирает и форматирует
LogProcessingModule --> FakeDbConnection : поле соединения
LogProcessingModule --> StreamWriter : поле потока
LogProcessingModule ..> File : настройки и строки
LogProcessingModule ..> Console : запись и итог
note right of ILogSink
  Объявлен в исходнике.
  Модуль к нему не обращается.
end note
@enduml
```

### После рефакторинга

`Program` читает конфигурацию и подбирает источник и приёмник. `LogProcessor` выполняет шаги над переданной последовательностью, а `SinkRegistry` выбирает фабрику по имени из настроек. Исходник [after.puml](lab4/after.puml).

```plantuml
@startuml
title После рефакторинга
skinparam classAttributeIconSize 0
class Program
class ProcessingOptions
class LogProcessor {
  +Process(lines) : ProcessingCounts
}
class LogEntry <<record>>
class ParsedLine <<record struct>>
class ProcessingCounts <<record struct>>
class SeverityFilter
class LogFormatter
interface ILogParser {
  +Parse(line) : ParsedLine
}
class PipeLogParser
class W3cLogParser
interface ILogSink {
  +Write(entry, rendered)
}
class SinkRegistry
interface ILogSinkFactory {
  +Name : string
  +Create(options) : ILogSink
}
class ConsoleSinkFactory
class SqliteSinkFactory
class FileSinkFactory
class LegacyDatabaseSinkFactory
class ConsoleSink
class SqliteSink
class FileSink
class LegacyDatabaseSink
Program ..> ProcessingOptions : читает конфигурацию
Program ..> SinkRegistry : выбирает приёмник
Program ..> LogProcessor : передаёт строки
LogProcessor --> ILogParser
LogProcessor --> SeverityFilter
LogProcessor --> LogFormatter
LogProcessor --> ILogSink
LogProcessor ..> ProcessingCounts
ILogParser ..> ParsedLine
ParsedLine --> LogEntry
ILogSink ..> LogEntry
ILogParser <|.. PipeLogParser
ILogParser <|.. W3cLogParser
SinkRegistry --> ILogSinkFactory
ILogSinkFactory ..> ProcessingOptions
ILogSinkFactory ..> ILogSink : создаёт
ILogSinkFactory <|.. ConsoleSinkFactory
ILogSinkFactory <|.. SqliteSinkFactory
ILogSinkFactory <|.. FileSinkFactory
ILogSinkFactory <|.. LegacyDatabaseSinkFactory
ConsoleSinkFactory ..> ConsoleSink : создаёт
SqliteSinkFactory ..> SqliteSink : создаёт
FileSinkFactory ..> FileSink : создаёт
LegacyDatabaseSinkFactory ..> LegacyDatabaseSink : создаёт
ILogSink <|.. ConsoleSink
ILogSink <|.. SqliteSink
ILogSink <|.. FileSink
ILogSink <|.. LegacyDatabaseSink
@enduml
```

## Нарушения SOLID в исходном модуле

Номера строк относятся к [учебной версии `LogProcessingModule.cs`](https://github.com/clgray/Lecture_Examples/blob/31a3515ec085079e1d6a763ed993ac1c72aad4b2/DesignPatterns/Implementation/_AntiPatterns/GodObject/LogProcessingModule.cs).

| Принцип | Строки | Что мешает изменению кода |
|---|---:|---|
| SRP | 52–76, 83–106, 112–137, 143–161, 215–234 | Настройки, ввод, форматирование, фильтрация и запись меняются по разным причинам. Например, правка формата строки и изменение способа подключения к БД затрагивают один класс. |
| OCP | 87–105, 174–198; 146–161 | Новый приёмник требует синхронной правки открытия и записи. Новый формат вывода требует правки ветвления `Format`. |
| LSP | 264–273 | Контракт `ILogSink` обещает всем клиентам транзакции, ротацию и цвет. При подстановке консольного приёмника вызов транзакции потребовал бы заглушки или исключения. В исходнике таких реализаций ещё нет. Это риск нарушения при подстановке, видимый из контракта. |
| ISP | 264–273 | Клиенту маршрутизации нужна запись. Интерфейс требует также `Flush`, транзакции, ротацию, размер файла и настройку цвета. |
| DIP | 36–43, 55–64, 90–96, 215–217 | Сценарий обработки сам выбирает файл, создаёт соединение и файловый поток. Тесту нельзя передать список строк и приёмник в памяти. |

## Применённые паттерны

| Паттерн | Где применён | Почему именно он |
|---|---|---|
| Абстрактная фабрика | Учебный пример `HeroFactory` | Одна фабрика выбирает пару «оружие и движение». Два независимо выбираемых фабричных метода позволили бы клиенту по ошибке скомбинировать части разных семейств. |
| Стратегия разбора | `ILogParser` в `LogProcessor` | У исходного формата и W3C отличаются правила чтения полей. Подстановка парсера оставляет общими фильтрацию, форматирование и запись. Шаблонный метод потребовал бы наследования без общего алгоритма разбора. |
| Фабрика приёмника | `ILogSinkFactory` в `SinkRegistry` | Консоль, файл и SQLite создаются по-разному. Реестр находит фабрику по имени, а процессор обращается к готовому `ILogSink`. Абстрактная фабрика семейств здесь избыточна, поскольку для запуска выбирается один приёмник. |

## Ключевые решения

1. Чтение вынесено из `LogProcessor`: в CLI передаётся `File.ReadLines`, в тесте — массив строк. Уровни фильтрует `SeverityFilter`, представление записи меняет `LogFormatter`, а способ записи принадлежит приёмнику. Для фильтра и форматирования оставлены конкретные небольшие классы. Интерфейсы нужны там, где есть несколько парсеров, приёмников или способов их создания.
2. В `SinkRegistry` используется поиск общедоступных реализаций `ILogSinkFactory` в сборке. Для проверки OCP временно добавлен `OcpProbeSink.cs` с приёмником и фабрикой. `git diff --name-only` вывел только этот файл. Конфигурация `sink=probe` во временной папке маршрутизировала все три подходящие записи в новый приёмник. После проверки временный файл удалён.
3. `PipeLogParser` сохраняет исходный формат и правила фильтрации. `W3cLogParser` читает новый порядок из каждой директивы `#Fields:`. Дополнительные поля сохраняются в SQLite в колонке `fields_json`. Метаданные исключаются из счётчиков. Для W3C уровни `Warning` и `Error` определяются кодами HTTP 4xx и 5xx соответственно.

Теперь смена формата исходных строк локализована в парсере. Для нового приёмника достаточно собственного файла и имени в конфигурации. Форматирование можно изменять независимо от способа записи.

## Тесты

```text
$ dotnet build LogHub/LogHub.slnx -c Release --no-incremental -warnaserror
Build succeeded.
    0 Warning(s)
    0 Error(s)

$ dotnet test LogHub/LogHub.slnx -c Release --no-build --verbosity normal
Test Run Successful.
Total tests: 14
     Passed: 14
```

В [тестах](../LogHub/LogHub.Tests/LogProcessingTests.cs) проверяются разбор обоих форматов, ошибочные строки, изменение порядка колонок, счётчики, выбор приёмника и поведение при неизвестном имени. В тесты передаются массивы и приёмники в памяти. Отключённых тестов нет.

Отдельно исходный `LogProcessingModule` и LogHub запускались на одном [совместимом файле](../LogHub/samples/legacy.log). Сравнение подтвердило одинаковый вывод и счётчики для консоли с plain и JSON, файла с CSV и учебного приёмника `database`. Содержимое файла совпало побайтно. Итог в каждом режиме: **записано 3, пропущено 2**.

[Тестовый W3C-файл](../LogHub/samples/w3c.log) содержит 60 строк данных, в том числе 4 ошибочные, и две схемы колонок. Оба приёмника выдали итог **записано 56, пропущено 4**. Запрос `SELECT COUNT(*) FROM logs` вернул 56, а в `fields_json` после смены схемы появились `c-ip` и `cs-uri-query` вместо `time-taken`.

## Что не получилось

Сборка учебного решения проходит с предупреждениями анализаторов из базового репозитория. В коде LogHub предупреждений нет, это проверяется отдельным CI с `-warnaserror`. В режиме совместимости сохранено исходное экранирование JSON, которое обрабатывает кавычки и не покрывает все управляющие символы. Расширение экранирования изменило бы вывод при сравнении с исходным модулем.

## Контрольные вопросы

1. `merge` объединяет истории веток и может создать коммит слияния. `rebase` переносит коммиты на новую базу и меняет их идентификаторы. Он удобен для своей ветки до публикации, для общей ветки безопаснее `merge`.
2. В `develop` сходятся проверенные рабочие изменения. Из `main` выпускаются стабильные версии с тегами.
3. Новый коммит в целевой ветке меняет базу сравнения Pull Request. GitHub пересчитывает возможность слияния, могут появиться конфликты или необходимость обновить проверки.
4. `origin` — собственный форк для публикации, `upstream` — учебный источник для получения обновлений.
5. `.gitignore` покрывает результаты сборки, кэши, IDE и временные файлы разных инструментов. Большая часть строк нужна для разных сред и типов артефактов.
6. SRP означает одну причину для изменения класса. У класса может быть несколько операций, если они обслуживают одну ответственность.
7. OCP разумно нарушить при разовом изменении стабильного правила, если интерфейс и механизм расширения добавят сложность без ожидаемых вариантов.
8. Если наследник `List<T>` запрещает `Add`, вызывающий код, рассчитанный на обычный список, получает неожиданное исключение или обход ограничения через ссылку базового типа.
9. Признак нарушения ISP — реализации держат пустые методы или бросают `NotSupportedException` на действия, не относящиеся к их роли.

## Источники

- Практикум кафедры КБ-2, раздел «Паттерны программирования», страницы 3–12 и 29–34.
- [Учебный `LogProcessingModule.cs`](https://github.com/clgray/Lecture_Examples/blob/31a3515ec085079e1d6a763ed993ac1c72aad4b2/DesignPatterns/Implementation/_AntiPatterns/GodObject/LogProcessingModule.cs) и [`GodObjectDemo` с исходным набором строк](https://github.com/clgray/Lecture_Examples/blob/31a3515ec085079e1d6a763ed993ac1c72aad4b2/DesignPatterns/Implementation/Program.cs#L287-L311).
- [Учебная реализация `HeroFactory`](https://github.com/clgray/Lecture_Examples/blob/31a3515ec085079e1d6a763ed993ac1c72aad4b2/DesignPatterns/Implementation/Creational/AbstractFactory/HeroFactory.cs) и [базовый workflow сборки](https://github.com/clgray/Lecture_Examples/blob/31a3515ec085079e1d6a763ed993ac1c72aad4b2/.github/workflows/build.yml).
- [Документация Microsoft.Data.Sqlite](https://learn.microsoft.com/en-us/dotnet/standard/data/sqlite/).
