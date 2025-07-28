# ?? Клиент NRECAccount для .NET 8

**Современный C# клиент для взаимодействия с сервером NRECAccount** - системой учета электроэнергопотребления нового поколения.

![.NET 8](https://img.shields.io/badge/.NET-8.0-512BD4) ![C#](https://img.shields.io/badge/C%23-12.0-239120) ![License](https://img.shields.io/badge/License-MIT-green)

## ?? Возможности

- ? **Полная поддержка протокола NRECAccount** - совместимость с C++ сервером
- ? **Получасовые данные (HALF файлы)** - точные измерения каждые 30 минут
- ? **Суточные данные (DAY файлы)** - агрегированные показания по дням
- ? **Минутные и месячные данные** - гибкость временных интервалов
- ? **Различные типы значений** - минимум, максимум, среднее, сумма
- ? **TCP протокол с CRC контролем** - надежная передача данных
- ? **Асинхронное программирование** - высокая производительность
- ? **Удобные методы-обертки** - простота использования

## ?? Типы данных

| Тип | Константа | Описание | Соответствие файлам |
|-----|-----------|----------|-------------------|
| **HALF** | `PARAM_TYPE_HALF` | Получасовые данные | *.HALF файлы |
| **DAY** | `PARAM_TYPE_DAY` | Суточные данные | *.DAY файлы |
| **MIN** | `PARAM_TYPE_MIN` | Минутные данные | Минутные файлы |
| **MONTH** | `PARAM_TYPE_MONTH` | Месячные данные | Месячные файлы |

### ?? Подтипы значений

- **VALUE** - Основное значение
- **MIN** - Минимальное значение за период
- **MAX** - Максимальное значение за период  
- **AVER** - Среднее значение за период
- **SUM** - Сумма значений за период

## ?? Установка

```bash
# Клонируйте репозиторий
git clone <repository-url>
cd NrecClientNet8/NrecAccountClient

# Соберите проект
dotnet build

# Запустите демонстрационное приложение
dotnet run
```

## ??? Быстрый старт

### Базовое использование

```csharp
using NrecAccountClient;
using NrecAccountClient.Protocol;

// Создание клиента
using var client = new NrecAccountClient();

// Подключение к серверу
bool connected = client.Connect("localhost", 7120);
if (!connected)
{
    throw new Exception("Не удалось подключиться к серверу");
}

// Получение исторических данных
var response = await client.GetEnergyDataHistoricalAsync(
    channelId: 1170,
    startDate: new DateTime(2024, 8, 15, 12, 0, 0),
    endDate: new DateTime(2024, 8, 15, 18, 0, 0)
);

if (response.Success)
{
    foreach (var dataPoint in response.DataPoints.Where(p => p.IsValid))
    {
        Console.WriteLine($"{dataPoint.DateTime:dd.MM.yyyy HH:mm} = {dataPoint.Value:F3} кВт*ч");
    }
}
```

## ?? Специализированные методы

### ?? Получасовые данные (HALF файлы)

```csharp
// Получение получасовых значений
var halfHourData = await client.GetHalfHourDataAsync(
    channelId: 1170,
    startDate: new DateTime(2024, 8, 15, 12, 0, 0),
    endDate: new DateTime(2024, 8, 15, 18, 0, 0),
    valueType: NrecProtocolConstants.PARAM_HALF_VALUE  // Основные значения
);

// Получение получасовых минимумов
var halfHourMins = await client.GetHalfHourDataAsync(
    channelId: 1170,
    startDate: new DateTime(2024, 8, 15, 12, 0, 0),
    endDate: new DateTime(2024, 8, 15, 18, 0, 0),
    valueType: NrecProtocolConstants.PARAM_HALF_MIN    // Минимумы
);

// Получение получасовых максимумов
var halfHourMaxs = await client.GetHalfHourDataAsync(
    channelId: 1170,
    startDate: new DateTime(2024, 8, 15, 12, 0, 0),
    endDate: new DateTime(2024, 8, 15, 18, 0, 0),
    valueType: NrecProtocolConstants.PARAM_HALF_MAX    // Максимумы
);
```

### ?? Суточные данные (DAY файлы)

```csharp
// Получение суточных значений
var dailyData = await client.GetDailyDataAsync(
    channelId: 1170,
    startDate: new DateTime(2024, 8, 15),
    endDate: new DateTime(2024, 8, 20),
    valueType: NrecProtocolConstants.PARAM_DAY_VALUE   // Основные значения
);

// Получение суточных сумм
var dailySums = await client.GetDailyDataAsync(
    channelId: 1170,
    startDate: new DateTime(2024, 8, 15),
    endDate: new DateTime(2024, 8, 20),
    valueType: NrecProtocolConstants.PARAM_DAY_SUM     // Суммы за день
);

// Анализ суточного потребления
var validData = dailyData.DataPoints.Where(p => p.IsValid).ToList();
if (validData.Count > 0)
{
    var totalConsumption = validData.Sum(p => p.Value);
    var avgDailyConsumption = validData.Average(p => p.Value);
    
    Console.WriteLine($"Общее потребление: {totalConsumption:F3} кВт*ч");
    Console.WriteLine($"Среднее суточное: {avgDailyConsumption:F3} кВт*ч");
}
```

### ?? Минутные данные

```csharp
// Получение детальных минутных данных
var minuteData = await client.GetMinuteDataAsync(
    channelId: 1170,
    startDate: new DateTime(2024, 8, 15, 14, 0, 0),
    endDate: new DateTime(2024, 8, 15, 16, 0, 0),
    valueType: NrecProtocolConstants.PARAM_MIN_VALUE
);
```

## ??? Универсальный метод

```csharp
// Максимальная гибкость выбора типа данных и подтипа
var customData = await client.GetEnergyDataByTypeAsync(
    channelId: 1170,
    startDate: new DateTime(2024, 8, 15),
    endDate: new DateTime(2024, 8, 16),
    dataType: NrecProtocolConstants.PARAM_TYPE_HALF,    // HALF файлы
    dataSubtype: NrecProtocolConstants.PARAM_HALF_MAX   // Максимальные значения
);
```

## ?? Анализ данных

```csharp
if (response.Success && response.DataPoints.Count > 0)
{
    // Статистика по валидным данным
    var validPoints = response.DataPoints.Where(p => p.IsValid).ToList();
    
    if (validPoints.Count > 0)
    {
        var statistics = new
        {
            Count = validPoints.Count,
            MinValue = validPoints.Min(p => p.Value),
            MaxValue = validPoints.Max(p => p.Value),
            AvgValue = validPoints.Average(p => p.Value),
            TotalValue = validPoints.Sum(p => p.Value),
            FirstTime = validPoints.Min(p => p.DateTime),
            LastTime = validPoints.Max(p => p.DateTime)
        };

        Console.WriteLine($"?? Статистика по {statistics.Count} записям:");
        Console.WriteLine($"   Min: {statistics.MinValue:F3} кВт*ч");
        Console.WriteLine($"   Max: {statistics.MaxValue:F3} кВт*ч");
        Console.WriteLine($"   Avg: {statistics.AvgValue:F3} кВт*ч");
        Console.WriteLine($"   Total: {statistics.TotalValue:F3} кВт*ч");
        Console.WriteLine($"   Period: {statistics.FirstTime:dd.MM.yyyy HH:mm} - {statistics.LastTime:dd.MM.yyyy HH:mm}");
    }
}
```

## ?? Обработка ошибок

```csharp
var response = await client.GetHalfHourDataAsync(channelId, startDate, endDate);

if (!response.Success)
{
    Console.WriteLine($"Ошибка: {response.ErrorMessage}");
    return;
}

foreach (var point in response.DataPoints)
{
    if (point.IsValid)
    {
        Console.WriteLine($"? {point.DateTime:dd.MM HH:mm} = {point.Value:F3} кВт*ч");
    }
    else
    {
        Console.WriteLine($"?? {point.DateTime:dd.MM HH:mm} - {point.StatusDescription}");
    }
}
```

## ??? Архитектура

### Основной класс: `NrecAccountClient`

```csharp
public class NrecAccountClient : IDisposable
{
    // Методы подключения
    public bool Connect(string host, int port);
    public void Disconnect();

    // Специализированные методы для типов данных
    public async Task<EnergyDataResponse> GetHalfHourDataAsync(...);  // HALF файлы
    public async Task<EnergyDataResponse> GetDailyDataAsync(...);     // DAY файлы
    public async Task<EnergyDataResponse> GetMinuteDataAsync(...);    // Минутные данные
    public async Task<EnergyDataResponse> GetMonthlyDataAsync(...);   // Месячные данные
    
    // Универсальный метод
    public async Task<EnergyDataResponse> GetEnergyDataByTypeAsync(...);
    
    // Утилиты
    public static string GetDataTypeDescription(byte dataType);
    public static string GetDataSubtypeDescription(byte dataSubtype);
}
```

### Структуры данных

```csharp
public class EnergyDataResponse
{
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
    public List<EnergyDataPoint> DataPoints { get; set; }
}

public class EnergyDataPoint
{
    public DateTime DateTime { get; set; }
    public double Value { get; set; }
    public byte Status { get; set; }
    public uint ChannelId { get; set; }
    public bool IsValid { get; set; }
    public string StatusDescription { get; set; }
}
```

## ?? Конфигурация

### Настройки по умолчанию

```csharp
public static class NrecProtocolConstants
{
    public const int DEFAULT_PORT = 7120;          // Порт сервера
    public const ushort ACCOUNT_IDENTIFIER = 0x9274; // Идентификатор протокола
    
    // Типы данных
    public const byte PARAM_TYPE_HALF = 3;  // Получасовые (HALF файлы)
    public const byte PARAM_TYPE_DAY = 4;   // Суточные (DAY файлы)
    public const byte PARAM_TYPE_MIN = 2;   // Минутные
    public const byte PARAM_TYPE_MONTH = 6; // Месячные
}
```

## ?? Статусы данных

| Код | Константа | Описание |
|-----|-----------|----------|
| 0 | `PARAM_STATUS_OK` | ? Данные корректны |
| 1 | `PARAM_STATUS_BAD_TYPE` | ? Неверный тип данных |
| 2 | `PARAM_STATUS_BAD_SUBTYPE` | ? Неверный подтип |
| 3 | `PARAM_STATUS_BAD_ITEM` | ? Неверный элемент |
| 4 | `PARAM_STATUS_NO_DATA` | ?? Нет данных |
| 5 | `PARAM_STATUS_BAD_DATA` | ? Поврежденные данные |

## ?? Диагностика

### Проверка подключения

```csharp
if (!client.Connect("localhost", 7120))
{
    Console.WriteLine("? Проверьте:");
    Console.WriteLine("   • Запущен ли сервер NRECAccount");
    Console.WriteLine("   • Доступен ли порт 7120");
    Console.WriteLine("   • Правильность сетевых настроек");
}
```

### Анализ ответов

```csharp
var response = await client.GetHalfHourDataAsync(channelId, startDate, endDate);

Console.WriteLine($"?? Результат запроса:");
Console.WriteLine($"   Success: {response.Success}");
Console.WriteLine($"   DataPoints: {response.DataPoints.Count}");
Console.WriteLine($"   Valid: {response.DataPoints.Count(p => p.IsValid)}");

if (!response.Success)
{
    Console.WriteLine($"   Error: {response.ErrorMessage}");
}
```

## ??? Системные требования

- **.NET 8.0** или выше
- **Windows/Linux/macOS** - кроссплатформенность
- **TCP подключение** к серверу NRECAccount
- **Сервер NRECAccount** должен быть запущен и доступен

## ?? Примеры использования

### Мониторинг энергопотребления

```csharp
// Ежедневный отчет по энергопотреблению
var dailyReport = await client.GetDailyDataAsync(
    channelId: 1170,
    startDate: DateTime.Today.AddDays(-7),  // Последняя неделя
    endDate: DateTime.Today
);

foreach (var day in dailyReport.DataPoints.Where(p => p.IsValid))
{
    Console.WriteLine($"{day.DateTime:dd.MM.yyyy}: {day.Value:F1} кВт*ч");
}
```

### Анализ пиковых нагрузок

```csharp
// Поиск пиковых получасовых значений
var peakAnalysis = await client.GetHalfHourDataAsync(
    channelId: 1170,
    startDate: DateTime.Today,
    endDate: DateTime.Today.AddHours(24),
    valueType: NrecProtocolConstants.PARAM_HALF_MAX  // Максимумы
);

var peaks = peakAnalysis.DataPoints
    .Where(p => p.IsValid && p.Value > 20.0)  // Пороговое значение
    .OrderByDescending(p => p.Value)
    .Take(5);

Console.WriteLine("?? Топ-5 пиковых нагрузок:");
foreach (var peak in peaks)
{
    Console.WriteLine($"   {peak.DateTime:dd.MM HH:mm} - {peak.Value:F1} кВт*ч");
}
```

## ?? Вклад в проект

1. **Fork** репозитория
2. Создайте **feature branch** (`git checkout -b feature/amazing-feature`)
3. **Commit** изменения (`git commit -m 'Add amazing feature'`)
4. **Push** в branch (`git push origin feature/amazing-feature`)
5. Откройте **Pull Request**

## ?? Лицензия

Распространяется под лицензией MIT. См. `LICENSE` для подробностей.

## ?? Поддержка

- ?? **Email**: support@example.com
- ?? **Issues**: [GitHub Issues](../../issues)
- ?? **Wiki**: [Документация](../../wiki)

## ?? Особенности реализации

- ? **Точное соответствие C++ протоколу** - байт-в-байт совместимость
- ? **CRC контроль данных** - защита от искажений при передаче
- ? **Автоматический расчет интервалов** - умное определение количества записей
- ? **Robust error handling** - детальная обработка всех видов ошибок
- ? **Async/await pattern** - современный асинхронный код
- ? **Memory management** - правильная работа с unmanaged memory
- ? **Comprehensive logging** - подробное логирование операций

---

*Создано с ?? для работы с системой учета электроэнергии NRECAccount*