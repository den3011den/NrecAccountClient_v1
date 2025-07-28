# ?? Техническая документация NrecAccountClient

## ?? Краткое описание

**NrecAccountClient** - это современный .NET 8 клиент для взаимодействия с сервером NRECAccount, предназначенный для получения данных энергопотребления. Поддерживает полный спектр операций протокола NREC с особым акцентом на работу с файлами HALF (получасовые) и DAY (суточные).

## ??? Архитектура

### Основной класс

```csharp
public class NrecAccountClient : IDisposable
```

#### Ключевые возможности:
- ? **TCP подключение с CRC контролем**
- ? **Работа с HALF файлами** (получасовые данные)
- ? **Работа с DAY файлами** (суточные данные)
- ? **Поддержка различных подтипов** (VALUE, MIN, MAX, AVER, SUM)
- ? **Асинхронные операции**
- ? **Автоматическое управление ресурсами**

## ?? Основные методы

### Подключение
```csharp
public bool Connect(string host, int port)
public void Disconnect()
```

### Специализированные методы по типам данных
```csharp
// HALF файлы (получасовые)
public async Task<EnergyDataResponse> GetHalfHourDataAsync(
    uint channelId, DateTime startDate, DateTime endDate, byte valueType)

// DAY файлы (суточные)  
public async Task<EnergyDataResponse> GetDailyDataAsync(
    uint channelId, DateTime startDate, DateTime endDate, byte valueType)

// Минутные данные
public async Task<EnergyDataResponse> GetMinuteDataAsync(
    uint channelId, DateTime startDate, DateTime endDate, byte valueType)

// Месячные данные
public async Task<EnergyDataResponse> GetMonthlyDataAsync(
    uint channelId, DateTime startDate, DateTime endDate, byte valueType)
```

### Универсальный метод
```csharp
public async Task<EnergyDataResponse> GetEnergyDataByTypeAsync(
    uint channelId, DateTime startDate, DateTime endDate, 
    byte dataType, byte dataSubtype)
```

## ?? Константы протокола

```csharp
public static class NrecProtocolConstants
{
    // Типы данных
    public const byte PARAM_TYPE_HALF = 3;   // HALF файлы
    public const byte PARAM_TYPE_DAY = 4;    // DAY файлы
    public const byte PARAM_TYPE_MIN = 2;    // Минутные
    public const byte PARAM_TYPE_MONTH = 6;  // Месячные
    
    // Подтипы для HALF файлов
    public const byte PARAM_HALF_VALUE = 1;  // Значения
    public const byte PARAM_HALF_MIN = 2;    // Минимумы
    public const byte PARAM_HALF_MAX = 3;    // Максимумы
    public const byte PARAM_HALF_AVER = 4;   // Средние
    public const byte PARAM_HALF_SUM = 5;    // Суммы
    
    // Подтипы для DAY файлов
    public const byte PARAM_DAY_VALUE = 1;   // Значения
    public const byte PARAM_DAY_MIN = 2;     // Минимумы
    public const byte PARAM_DAY_MAX = 3;     // Максимумы
    public const byte PARAM_DAY_AVER = 4;    // Средние
    public const byte PARAM_DAY_SUM = 5;     // Суммы
    
    // Сетевые настройки
    public const int DEFAULT_PORT = 7120;
    public const ushort ACCOUNT_IDENTIFIER = 0x9274;
}
```

## ?? Структуры данных

### Ответ с данными
```csharp
public class EnergyDataResponse
{
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
    public List<EnergyDataPoint> DataPoints { get; set; }
}
```

### Точка данных
```csharp
public class EnergyDataPoint
{
    public DateTime DateTime { get; set; }     // Время измерения
    public double Value { get; set; }          // Значение в кВт*ч
    public byte Status { get; set; }           // Статус данных
    public uint ChannelId { get; set; }        // ID канала
    public bool IsValid { get; set; }          // Валидность данных
    public string StatusDescription { get; set; } // Описание статуса
}
```

## ?? Статусы данных

| Код | Константа | Описание |
|-----|-----------|----------|
| 0 | `PARAM_STATUS_OK` | ? Данные корректны |
| 1 | `PARAM_STATUS_BAD_TYPE` | ? Неверный тип |
| 2 | `PARAM_STATUS_BAD_SUBTYPE` | ? Неверный подтип |
| 3 | `PARAM_STATUS_BAD_ITEM` | ? Неверный элемент |
| 4 | `PARAM_STATUS_NO_DATA` | ?? Нет данных |
| 5 | `PARAM_STATUS_BAD_DATA` | ? Поврежденные данные |

## ?? Примеры использования

### Получасовые данные (HALF файлы)
```csharp
var response = await client.GetHalfHourDataAsync(
    channelId: 1170,
    startDate: DateTime.Parse("2024-08-15 12:00"),
    endDate: DateTime.Parse("2024-08-15 18:00"),
    valueType: NrecProtocolConstants.PARAM_HALF_VALUE
);
```

### Суточные данные (DAY файлы)
```csharp
var response = await client.GetDailyDataAsync(
    channelId: 1170,
    startDate: DateTime.Parse("2024-08-15"),
    endDate: DateTime.Parse("2024-08-20"),
    valueType: NrecProtocolConstants.PARAM_DAY_SUM
);
```

### Универсальный запрос
```csharp
var response = await client.GetEnergyDataByTypeAsync(
    channelId: 1170,
    startDate: DateTime.Parse("2024-08-15"),
    endDate: DateTime.Parse("2024-08-16"),
    dataType: NrecProtocolConstants.PARAM_TYPE_HALF,
    dataSubtype: NrecProtocolConstants.PARAM_HALF_MAX
);
```

## ?? Внутренняя реализация

### Протокол связи
- **TCP соединение** на порт 7120
- **CRC контроль** данных (алгоритм Modbus)
- **Контрольная сумма** заголовков
- **Бинарные структуры** совместимые с C++

### Расчет интервалов
```csharp
private int CalculateIntervalsByDataType(DateTime start, DateTime end, byte dataType)
{
    var totalTime = end - start;
    
    return dataType switch
    {
        PARAM_TYPE_MIN => (int)Math.Ceiling(totalTime.TotalMinutes),
        PARAM_TYPE_HALF => (int)Math.Ceiling(totalTime.TotalMinutes / 30.0),
        PARAM_TYPE_DAY => (int)Math.Ceiling(totalTime.TotalDays),
        PARAM_TYPE_MONTH => (int)Math.Ceiling(totalTime.TotalDays / 30.0),
        _ => (int)Math.Ceiling(totalTime.TotalMinutes / 30.0)
    };
}
```

### Управление памятью
```csharp
// Преобразование структур в байты
private byte[] StructureToBytes<T>(T structure) where T : struct
{
    var size = Marshal.SizeOf<T>();
    var bytes = new byte[size];
    var handle = GCHandle.Alloc(bytes, GCHandleType.Pinned);
    
    try
    {
        Marshal.StructureToPtr(structure, handle.AddrOfPinnedObject(), false);
    }
    finally
    {
        handle.Free(); // Обязательная очистка
    }
    
    return bytes;
}
```

## ??? Обработка ошибок

### Типы ошибок
1. **Сетевые ошибки** - проблемы подключения
2. **Протокольные ошибки** - неверные данные протокола
3. **Временные ошибки** - таймауты, ожидание сервера
4. **Данные ошибки** - проблемы с CRC, структурами

### Стратегия восстановления
```csharp
// Автоматическое переподключение
Disconnect();
if (!Connect(String.IsNullOrEmpty(SD.Server) ? "localhost" : SD.Server, int.IsPositive(SD.Port) ? SD.Port : NrecProtocolConstants.DEFAULT_PORT))
{
    return new EnergyDataResponse 
    { 
        Success = false, 
        ErrorMessage = "Не удалось подключиться к серверу" 
    };
}
```

## ?? Производительность

### Оптимизации
- ? **Единственное подключение** на запрос
- ? **Асинхронные операции** без блокировки UI
- ? **Streaming чтение** больших объемов данных
- ? **Автоматическая очистка** ресурсов

### Рекомендации
- Используйте `using` для автоматической очистки
- Обрабатывайте исключения на уровне приложения
- Добавляйте паузы между запросами при массовой обработке
- Валидируйте входные данные перед запросами

## ?? Жизненный цикл

```csharp
// 1. Создание клиента
using var client = new NrecAccountClient();

// 2. Подключение
if (!client.Connect("localhost", 7120))
    throw new Exception("Connection failed");

// 3. Запросы данных  
var response = await client.GetHalfHourDataAsync(...);

// 4. Обработка данных
if (response.Success)
{
    foreach (var point in response.DataPoints.Where(p => p.IsValid))
    {
        // Обработка валидных данных
    }
}

// 5. Автоматическое закрытие (using statement)
```

## ?? Тестирование

### Unit тесты
```csharp
[Fact]
public async Task GetHalfHourData_ValidChannel_ReturnsData()
{
    // Arrange
    using var client = new NrecAccountClient();
    client.Connect("localhost", 7120);
    
    // Act
    var response = await client.GetHalfHourDataAsync(
        1170, DateTime.Now.AddDays(-1), DateTime.Now);
    
    // Assert
    Assert.True(response.Success);
    Assert.NotEmpty(response.DataPoints);
}
```

## ?? Зависимости

- **.NET 8.0** - базовая платформа
- **System.Net.Sockets** - TCP соединения
- **System.Runtime.InteropServices** - работа с unmanaged памятью

## ?? Развертывание

### Конфигурация
```json
{
  "NrecServer": {
    "Host": "localhost",
    "Port": 7120,
    "TimeoutSeconds": 30,
    "MaxRetries": 3
  }
}
```

### Docker
```dockerfile
FROM mcr.microsoft.com/dotnet/runtime:8.0
COPY bin/Release/net8.0/ ./
ENTRYPOINT ["dotnet", "NrecAccountClient.dll"]
```

---
*Техническая документация для NrecAccountClient v1.0*