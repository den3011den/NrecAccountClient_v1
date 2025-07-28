# ?? Краткое руководство по NrecAccountClient

## Основной класс: `NrecAccountClient`

Главный класс для взаимодействия с сервером NRECAccount, предоставляющий удобные методы для получения данных энергопотребления.

### ?? Подключение к серверу

```csharp
using var client = new NrecAccountClient();

// Подключение к локальному серверу
bool connected = client.Connect("localhost", 7120);
if (!connected)
{
    throw new Exception("Не удалось подключиться к серверу");
}
```

### ?? Основные методы получения данных

#### 1. Получасовые данные (HALF файлы)
```csharp
// Основные значения
var values = await client.GetHalfHourDataAsync(
    channelId: 1170,
    startDate: new DateTime(2024, 8, 15, 12, 0, 0),
    endDate: new DateTime(2024, 8, 15, 18, 0, 0),
    valueType: NrecProtocolConstants.PARAM_HALF_VALUE
);

// Максимальные значения за получасовые интервалы
var maxValues = await client.GetHalfHourDataAsync(
    channelId: 1170,
    startDate: new DateTime(2024, 8, 15, 12, 0, 0),
    endDate: new DateTime(2024, 8, 15, 18, 0, 0),
    valueType: NrecProtocolConstants.PARAM_HALF_MAX
);
```

#### 2. Суточные данные (DAY файлы)
```csharp
// Суточные значения
var dailyValues = await client.GetDailyDataAsync(
    channelId: 1170,
    startDate: new DateTime(2024, 8, 15),
    endDate: new DateTime(2024, 8, 20),
    valueType: NrecProtocolConstants.PARAM_DAY_VALUE
);

// Суточные суммы
var dailySums = await client.GetDailyDataAsync(
    channelId: 1170,
    startDate: new DateTime(2024, 8, 15),
    endDate: new DateTime(2024, 8, 20),
    valueType: NrecProtocolConstants.PARAM_DAY_SUM
);
```

#### 3. Минутные данные
```csharp
var minuteData = await client.GetMinuteDataAsync(
    channelId: 1170,
    startDate: new DateTime(2024, 8, 15, 14, 0, 0),
    endDate: new DateTime(2024, 8, 15, 16, 0, 0)
);
```

#### 4. Универсальный метод
```csharp
var customData = await client.GetEnergyDataByTypeAsync(
    channelId: 1170,
    startDate: new DateTime(2024, 8, 15),
    endDate: new DateTime(2024, 8, 16),
    dataType: NrecProtocolConstants.PARAM_TYPE_HALF,    // HALF файлы
    dataSubtype: NrecProtocolConstants.PARAM_HALF_AVER  // Средние значения
);
```

### ?? Обработка результатов

```csharp
var response = await client.GetHalfHourDataAsync(channelId, startDate, endDate);

if (response.Success)
{
    Console.WriteLine($"Получено {response.DataPoints.Count} записей");
    
    // Обработка валидных данных
    var validData = response.DataPoints.Where(p => p.IsValid);
    foreach (var point in validData)
    {
        Console.WriteLine($"{point.DateTime:dd.MM HH:mm} = {point.Value:F3} кВт*ч");
    }
    
    // Статистика
    if (validData.Any())
    {
        var total = validData.Sum(p => p.Value);
        var average = validData.Average(p => p.Value);
        var maximum = validData.Max(p => p.Value);
        
        Console.WriteLine($"Общее потребление: {total:F1} кВт*ч");
        Console.WriteLine($"Среднее значение: {average:F2} кВт*ч");
        Console.WriteLine($"Максимальное значение: {maximum:F2} кВт*ч");
    }
}
else
{
    Console.WriteLine($"Ошибка: {response.ErrorMessage}");
}
```

### ?? Константы протокола

#### Типы данных
```csharp
NrecProtocolConstants.PARAM_TYPE_HALF   = 3;  // HALF файлы (получасовые)
NrecProtocolConstants.PARAM_TYPE_DAY    = 4;  // DAY файлы (суточные)  
NrecProtocolConstants.PARAM_TYPE_MIN    = 2;  // Минутные данные
NrecProtocolConstants.PARAM_TYPE_MONTH  = 6;  // Месячные данные
```

#### Подтипы для HALF файлов
```csharp
NrecProtocolConstants.PARAM_HALF_VALUE  = 1;  // Основное значение
NrecProtocolConstants.PARAM_HALF_MIN    = 2;  // Минимум за интервал
NrecProtocolConstants.PARAM_HALF_MAX    = 3;  // Максимум за интервал
NrecProtocolConstants.PARAM_HALF_AVER   = 4;  // Среднее за интервал
NrecProtocolConstants.PARAM_HALF_SUM    = 5;  // Сумма за интервал
```

#### Подтипы для DAY файлов
```csharp
NrecProtocolConstants.PARAM_DAY_VALUE   = 1;  // Основное значение
NrecProtocolConstants.PARAM_DAY_MIN     = 2;  // Минимум за день
NrecProtocolConstants.PARAM_DAY_MAX     = 3;  // Максимум за день
NrecProtocolConstants.PARAM_DAY_AVER    = 4;  // Среднее за день
NrecProtocolConstants.PARAM_DAY_SUM     = 5;  // Сумма за день
```

### ?? Статусы данных

```csharp
// Проверка статуса каждой точки данных
foreach (var point in response.DataPoints)
{
    if (point.IsValid)
    {
        Console.WriteLine($"? {point.DateTime:HH:mm} = {point.Value:F2} кВт*ч");
    }
    else
    {
        Console.WriteLine($"?? {point.DateTime:HH:mm} - {point.StatusDescription}");
    }
}
```

### ?? Практические примеры

#### Анализ суточного профиля
```csharp
var dailyProfile = await client.GetHalfHourDataAsync(
    channelId: 1170,
    startDate: DateTime.Today,
    endDate: DateTime.Today.AddDays(1)
);

// Группировка по часам
var hourlyAverage = dailyProfile.DataPoints
    .Where(p => p.IsValid)
    .GroupBy(p => p.DateTime.Hour)
    .ToDictionary(g => g.Key, g => g.Average(p => p.Value));

foreach (var (hour, avg) in hourlyAverage)
{
    Console.WriteLine($"{hour:00}:00 - среднее потребление: {avg:F2} кВт*ч");
}
```

#### Поиск пиковых нагрузок
```csharp
var weekData = await client.GetHalfHourDataAsync(
    channelId: 1170,
    startDate: DateTime.Today.AddDays(-7),
    endDate: DateTime.Today
);

var peaks = weekData.DataPoints
    .Where(p => p.IsValid && p.Value > 20.0)  // Пороговое значение
    .OrderByDescending(p => p.Value)
    .Take(5);

Console.WriteLine("?? Топ-5 пиковых нагрузок:");
foreach (var peak in peaks)
{
    Console.WriteLine($"   {peak.DateTime:dd.MM HH:mm} - {peak.Value:F1} кВт*ч");
}
```

### ?? Настройки по умолчанию

```csharp
// Настройки подключения
string defaultHost = "localhost";
int defaultPort = NrecProtocolConstants.DEFAULT_PORT; // 7120

// Идентификатор протокола
ushort accountIdentifier = NrecProtocolConstants.ACCOUNT_IDENTIFIER; // 0x9274
```

### ?? Полная документация

- **[README.md](README.md)** - Подробное описание всех возможностей
- **[EXAMPLES.md](EXAMPLES.md)** - Расширенные примеры использования  
- **[TECHNICAL.md](TECHNICAL.md)** - Техническая документация

---

*Этот краткий справочник поможет быстро начать работу с NrecAccountClient*