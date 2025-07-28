# ?? Примеры использования NrecAccountClient

Данный файл содержит практические примеры использования клиента NRECAccount для различных сценариев работы с энергоданными.

## ?? Базовые примеры

### 1. Простое подключение и получение данных

```csharp
using NrecAccountClient;
using NrecAccountClient.Protocol;

class Program
{
    static async Task Main(string[] args)
    {
        using var client = new NrecAccountClient();
        
        // Подключение
        if (!client.Connect("localhost", 7120))
        {
            Console.WriteLine("Ошибка подключения к серверу");
            return;
        }
        
        // Получение получасовых данных за последние 12 часов
        var response = await client.GetHalfHourDataAsync(
            channelId: 1170,
            startDate: DateTime.Now.AddHours(-12),
            endDate: DateTime.Now
        );
        
        if (response.Success)
        {
            Console.WriteLine($"Получено {response.DataPoints.Count} записей");
            foreach (var point in response.DataPoints.Where(p => p.IsValid))
            {
                Console.WriteLine($"{point.DateTime:HH:mm} = {point.Value:F2} кВт*ч");
            }
        }
    }
}
```

## ?? Работа с HALF файлами (получасовые данные)

### 2. Анализ энергопотребления по получасовым интервалам

```csharp
public class HalfHourAnalyzer
{
    private readonly NrecAccountClient _client;
    
    public HalfHourAnalyzer(NrecAccountClient client)
    {
        _client = client;
    }
    
    public async Task AnalyzeDailyPattern(uint channelId, DateTime date)
    {
        Console.WriteLine($"?? Анализ суточного профиля потребления: {date:dd.MM.yyyy}");
        
        // Получаем все типы получасовых данных
        var values = await _client.GetHalfHourDataAsync(
            channelId, date, date.AddDays(1), 
            NrecProtocolConstants.PARAM_HALF_VALUE);
            
        var minimums = await _client.GetHalfHourDataAsync(
            channelId, date, date.AddDays(1), 
            NrecProtocolConstants.PARAM_HALF_MIN);
            
        var maximums = await _client.GetHalfHourDataAsync(
            channelId, date, date.AddDays(1), 
            NrecProtocolConstants.PARAM_HALF_MAX);
        
        if (values.Success && minimums.Success && maximums.Success)
        {
            Console.WriteLine("\n?? Почасовой профиль:");
            Console.WriteLine("Час    | Значение | Минимум | Максимум | Разброс");
            Console.WriteLine("-------|----------|---------|----------|--------");
            
            for (int hour = 0; hour < 24; hour++)
            {
                var hourlyValues = values.DataPoints
                    .Where(p => p.DateTime.Hour == hour && p.IsValid)
                    .ToList();
                    
                var hourlyMins = minimums.DataPoints
                    .Where(p => p.DateTime.Hour == hour && p.IsValid)
                    .ToList();
                    
                var hourlyMaxs = maximums.DataPoints
                    .Where(p => p.DateTime.Hour == hour && p.IsValid)
                    .ToList();
                
                if (hourlyValues.Any())
                {
                    var avgValue = hourlyValues.Average(p => p.Value);
                    var minValue = hourlyMins.Any() ? hourlyMins.Average(p => p.Value) : 0;
                    var maxValue = hourlyMaxs.Any() ? hourlyMaxs.Average(p => p.Value) : 0;
                    var spread = maxValue - minValue;
                    
                    Console.WriteLine($"{hour:00}:00  | {avgValue:F2}     | {minValue:F2}    | {maxValue:F2}     | {spread:F2}");
                }
            }
            
            // Поиск пиковых времен
            var allValidValues = values.DataPoints.Where(p => p.IsValid).ToList();
            if (allValidValues.Any())
            {
                var peakConsumption = allValidValues.OrderByDescending(p => p.Value).First();
                var minConsumption = allValidValues.OrderBy(p => p.Value).First();
                
                Console.WriteLine($"\n?? Пиковое потребление: {peakConsumption.Value:F2} кВт*ч в {peakConsumption.DateTime:HH:mm}");
                Console.WriteLine($"?? Минимальное потребление: {minConsumption.Value:F2} кВт*ч в {minConsumption.DateTime:HH:mm}");
            }
        }
    }
    
    public async Task FindAnomalies(uint channelId, DateTime startDate, int days)
    {
        Console.WriteLine($"?? Поиск аномалий в потреблении за {days} дней");
        
        var endDate = startDate.AddDays(days);
        var response = await _client.GetHalfHourDataAsync(channelId, startDate, endDate);
        
        if (response.Success && response.DataPoints.Count > 0)
        {
            var validData = response.DataPoints.Where(p => p.IsValid).ToList();
            var average = validData.Average(p => p.Value);
            var stdDev = Math.Sqrt(validData.Average(p => Math.Pow(p.Value - average, 2)));
            
            // Аномалии - отклонения больше 2 стандартных отклонений
            var anomalies = validData
                .Where(p => Math.Abs(p.Value - average) > 2 * stdDev)
                .OrderByDescending(p => Math.Abs(p.Value - average))
                .Take(10);
            
            Console.WriteLine($"?? Статистика: среднее = {average:F2}, ? = {stdDev:F2}");
            Console.WriteLine("\n?? Найденные аномалии:");
            
            foreach (var anomaly in anomalies)
            {
                var deviation = (anomaly.Value - average) / stdDev;
                var type = deviation > 0 ? "?? Высокое" : "?? Низкое";
                Console.WriteLine($"{type}: {anomaly.DateTime:dd.MM HH:mm} = {anomaly.Value:F2} кВт*ч (отклонение: {deviation:F1}?)");
            }
        }
    }
}
```

## ?? Работа с DAY файлами (суточные данные)

### 3. Анализ суточного потребления

```csharp
public class DailyAnalyzer
{
    private readonly NrecAccountClient _client;
    
    public DailyAnalyzer(NrecAccountClient client)
    {
        _client = client;
    }
    
    public async Task GenerateMonthlyReport(uint channelId, DateTime month)
    {
        var startDate = new DateTime(month.Year, month.Month, 1);
        var endDate = startDate.AddMonths(1);
        
        Console.WriteLine($"?? Месячный отчет за {month:MMMM yyyy}");
        
        // Получаем суточные данные разных типов
        var dailyValues = await _client.GetDailyDataAsync(
            channelId, startDate, endDate, 
            NrecProtocolConstants.PARAM_DAY_VALUE);
            
        var dailySums = await _client.GetDailyDataAsync(
            channelId, startDate, endDate, 
            NrecProtocolConstants.PARAM_DAY_SUM);
        
        if (dailyValues.Success && dailySums.Success)
        {
            var validValues = dailyValues.DataPoints.Where(p => p.IsValid).ToList();
            var validSums = dailySums.DataPoints.Where(p => p.IsValid).ToList();
            
            Console.WriteLine("\n?? Суточная статистика:");
            Console.WriteLine("Дата       | Среднее | Сумма   | Тип дня");
            Console.WriteLine("-----------|---------|---------|--------");
            
            foreach (var day in validValues.OrderBy(p => p.DateTime))
            {
                var sum = validSums.FirstOrDefault(s => s.DateTime.Date == day.DateTime.Date);
                var dayType = GetDayType(day.DateTime);
                
                Console.WriteLine($"{day.DateTime:dd.MM.yyyy} | {day.Value:F2}    | {sum?.Value:F2}   | {dayType}");
            }
            
            // Статистика по месяцу
            if (validValues.Any())
            {
                var monthlyTotal = validSums.Sum(p => p.Value);
                var dailyAverage = validValues.Average(p => p.Value);
                var maxDay = validValues.OrderByDescending(p => p.Value).First();
                var minDay = validValues.OrderBy(p => p.Value).First();
                
                Console.WriteLine($"\n?? Итоги месяца:");
                Console.WriteLine($"   Общее потребление: {monthlyTotal:F1} кВт*ч");
                Console.WriteLine($"   Среднее за день: {dailyAverage:F1} кВт*ч");
                Console.WriteLine($"   Максимум: {maxDay.Value:F1} кВт*ч ({maxDay.DateTime:dd.MM})");
                Console.WriteLine($"   Минимум: {minDay.Value:F1} кВт*ч ({minDay.DateTime:dd.MM})");
            }
        }
    }
    
    public async Task CompareWeekdays(uint channelId, DateTime startDate, int weeks)
    {
        Console.WriteLine($"?? Сравнение потребления по дням недели за {weeks} недель");
        
        var endDate = startDate.AddDays(weeks * 7);
        var response = await _client.GetDailyDataAsync(channelId, startDate, endDate);
        
        if (response.Success)
        {
            var validData = response.DataPoints.Where(p => p.IsValid).ToList();
            var weekdayStats = validData
                .GroupBy(p => p.DateTime.DayOfWeek)
                .ToDictionary(
                    g => g.Key,
                    g => new { Avg = g.Average(x => x.Value), Count = g.Count() }
                );
            
            Console.WriteLine("\nДень недели    | Среднее | Кол-во дней");
            Console.WriteLine("---------------|---------|------------");
            
            var daysOrder = new[] { 
                DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, 
                DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday 
            };
            
            foreach (var day in daysOrder)
            {
                if (weekdayStats.ContainsKey(day))
                {
                    var stats = weekdayStats[day];
                    var dayName = GetRussianDayName(day);
                    Console.WriteLine($"{dayName,-14} | {stats.Avg:F2}    | {stats.Count}");
                }
            }
            
            // Находим самый энергозатратный день недели
            var maxWeekday = weekdayStats.OrderByDescending(kvp => kvp.Value.Avg).First();
            var minWeekday = weekdayStats.OrderBy(kvp => kvp.Value.Avg).First();
            
            Console.WriteLine($"\n?? Максимальное потребление: {GetRussianDayName(maxWeekday.Key)} ({maxWeekday.Value.Avg:F1} кВт*ч)");
            Console.WriteLine($"?? Минимальное потребление: {GetRussianDayName(minWeekday.Key)} ({minWeekday.Value.Avg:F1} кВт*ч)");
        }
    }
    
    private string GetDayType(DateTime date)
    {
        return date.DayOfWeek switch
        {
            DayOfWeek.Saturday or DayOfWeek.Sunday => "Выходной",
            _ => "Рабочий"
        };
    }
    
    private string GetRussianDayName(DayOfWeek day)
    {
        return day switch
        {
            DayOfWeek.Monday => "Понедельник",
            DayOfWeek.Tuesday => "Вторник", 
            DayOfWeek.Wednesday => "Среда",
            DayOfWeek.Thursday => "Четверг",
            DayOfWeek.Friday => "Пятница",
            DayOfWeek.Saturday => "Суббота",
            DayOfWeek.Sunday => "Воскресенье",
            _ => day.ToString()
        };
    }
}
```

## ?? Универсальные методы

### 4. Сравнение разных типов данных

```csharp
public class DataTypeComparator
{
    private readonly NrecAccountClient _client;
    
    public DataTypeComparator(NrecAccountClient client)
    {
        _client = client;
    }
    
    public async Task CompareDataTypes(uint channelId, DateTime date)
    {
        Console.WriteLine($"?? Сравнение типов данных для канала {channelId} на {date:dd.MM.yyyy}");
        
        // Определяем типы данных для сравнения
        var dataTypes = new[]
        {
            (NrecProtocolConstants.PARAM_TYPE_MIN, NrecProtocolConstants.PARAM_MIN_VALUE, "Минутные", TimeSpan.FromHours(2)),
            (NrecProtocolConstants.PARAM_TYPE_HALF, NrecProtocolConstants.PARAM_HALF_VALUE, "Получасовые", TimeSpan.FromHours(12)),
            (NrecProtocolConstants.PARAM_TYPE_DAY, NrecProtocolConstants.PARAM_DAY_VALUE, "Суточные", TimeSpan.FromDays(7))
        };
        
        Console.WriteLine("\nТип данных    | Записей | Валидных | Период покрытия");
        Console.WriteLine("--------------|---------|----------|----------------");
        
        foreach (var (dataType, subType, name, duration) in dataTypes)
        {
            var response = await _client.GetEnergyDataByTypeAsync(
                channelId, date, date.Add(duration), dataType, subType);
            
            if (response.Success)
            {
                var validCount = response.DataPoints.Count(p => p.IsValid);
                var firstValid = response.DataPoints.FirstOrDefault(p => p.IsValid);
                var lastValid = response.DataPoints.LastOrDefault(p => p.IsValid);
                
                var coverage = firstValid != null && lastValid != null 
                    ? $"{firstValid.DateTime:dd.MM HH:mm} - {lastValid.DateTime:dd.MM HH:mm}"
                    : "Нет данных";
                
                Console.WriteLine($"{name,-13} | {response.DataPoints.Count,7} | {validCount,8} | {coverage}");
            }
            else
            {
                Console.WriteLine($"{name,-13} | {"Ошибка",7} | {"N/A",8} | {response.ErrorMessage}");
            }
            
            await Task.Delay(200); // Пауза между запросами
        }
    }
    
    public async Task AnalyzeDataQuality(uint channelId, DateTime startDate, int days)
    {
        Console.WriteLine($"?? Анализ качества данных за {days} дней");
        
        var endDate = startDate.AddDays(days);
        var response = await _client.GetHalfHourDataAsync(channelId, startDate, endDate);
        
        if (response.Success)
        {
            var totalPoints = response.DataPoints.Count;
            var statusGroups = response.DataPoints
                .GroupBy(p => p.Status)
                .ToDictionary(g => g.Key, g => g.Count());
            
            Console.WriteLine($"\n?? Качество данных (всего {totalPoints} записей):");
            
            foreach (var (status, count) in statusGroups.OrderBy(kvp => kvp.Key))
            {
                var percentage = (count * 100.0) / totalPoints;
                var description = GetStatusDescription(status);
                var indicator = status == 0 ? "?" : "??";
                
                Console.WriteLine($"{indicator} {description}: {count} ({percentage:F1}%)");
            }
            
            // Анализ пропусков данных
            var validPoints = response.DataPoints.Where(p => p.IsValid).OrderBy(p => p.DateTime).ToList();
            if (validPoints.Count > 1)
            {
                var gaps = new List<(DateTime start, DateTime end, TimeSpan duration)>();
                
                for (int i = 1; i < validPoints.Count; i++)
                {
                    var gap = validPoints[i].DateTime - validPoints[i-1].DateTime;
                    if (gap > TimeSpan.FromMinutes(35)) // Больше обычного получасового интервала
                    {
                        gaps.Add((validPoints[i-1].DateTime, validPoints[i].DateTime, gap));
                    }
                }
                
                if (gaps.Any())
                {
                    Console.WriteLine($"\n?? Найдено {gaps.Count} пропусков в данных:");
                    foreach (var gap in gaps.Take(5)) // Показываем первые 5
                    {
                        Console.WriteLine($"   {gap.start:dd.MM HH:mm} - {gap.end:dd.MM HH:mm} ({gap.duration.TotalHours:F1}ч)");
                    }
                }
                else
                {
                    Console.WriteLine("\n? Пропусков в данных не обнаружено");
                }
            }
        }
    }
    
    private string GetStatusDescription(byte status)
    {
        return status switch
        {
            0 => "Данные корректны",
            1 => "Неверный тип",
            2 => "Неверный подтип",
            3 => "Неверный элемент", 
            4 => "Нет данных",
            5 => "Поврежденные данные",
            _ => $"Неизвестный статус ({status})"
        };
    }
}
```

## ?? Обработка ошибок и восстановление

### 5. Надежный клиент с повторными попытками

```csharp
public class RobustEnergyClient
{
    private readonly NrecAccountClient _client;
    private readonly int _maxRetries;
    private readonly TimeSpan _retryDelay;
    
    public RobustEnergyClient(int maxRetries = 3, TimeSpan? retryDelay = null)
    {
        _client = new NrecAccountClient();
        _maxRetries = maxRetries;
        _retryDelay = retryDelay ?? TimeSpan.FromSeconds(2);
    }
    
    public async Task<EnergyDataResponse> GetDataWithRetry(
        uint channelId, DateTime startDate, DateTime endDate,
        byte dataType = NrecProtocolConstants.PARAM_TYPE_HALF,
        byte subType = NrecProtocolConstants.PARAM_HALF_VALUE)
    {
        for (int attempt = 1; attempt <= _maxRetries; attempt++)
        {
            try
            {
                // Переподключаемся при каждой попытке
                if (!_client.Connect("localhost", 7120))
                {
                    Console.WriteLine($"Попытка {attempt}: Ошибка подключения");
                    if (attempt < _maxRetries)
                    {
                        await Task.Delay(_retryDelay);
                        continue;
                    }
                    return new EnergyDataResponse 
                    { 
                        Success = false, 
                        ErrorMessage = "Не удалось подключиться после всех попыток" 
                    };
                }
                
                var response = await _client.GetEnergyDataByTypeAsync(
                    channelId, startDate, endDate, dataType, subType);
                
                if (response.Success)
                {
                    Console.WriteLine($"? Данные получены с попытки {attempt}");
                    return response;
                }
                else
                {
                    Console.WriteLine($"Попытка {attempt}: {response.ErrorMessage}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Попытка {attempt}: Исключение - {ex.Message}");
            }
            
            if (attempt < _maxRetries)
            {
                Console.WriteLine($"Ожидание {_retryDelay.TotalSeconds}с перед повторной попыткой...");
                await Task.Delay(_retryDelay);
            }
        }
        
        return new EnergyDataResponse 
        { 
            Success = false, 
            ErrorMessage = $"Не удалось получить данные после {_maxRetries} попыток" 
        };
    }
    
    public void Dispose()
    {
        _client?.Dispose();
    }
}
```

## ?? Пример полного приложения

### 6. Консольное приложение для мониторинга

```csharp
class EnergyMonitoringApp
{
    private readonly NrecAccountClient _client;
    private readonly uint[] _monitoredChannels = { 1170, 1171, 1174, 1175 };
    
    public EnergyMonitoringApp()
    {
        _client = new NrecAccountClient();
    }
    
    static async Task Main(string[] args)
    {
        var app = new EnergyMonitoringApp();
        await app.RunAsync();
    }
    
    public async Task RunAsync()
    {
        Console.WriteLine("?? Система мониторинга энергопотребления");
        Console.WriteLine("==========================================");
        
        if (!_client.Connect("localhost", 7120))
        {
            Console.WriteLine("? Не удалось подключиться к серверу");
            return;
        }
        
        while (true)
        {
            Console.WriteLine("\nВыберите действие:");
            Console.WriteLine("1. Текущее состояние всех каналов");
            Console.WriteLine("2. Суточный отчет");
            Console.WriteLine("3. Недельная статистика");
            Console.WriteLine("4. Поиск аномалий");
            Console.WriteLine("5. Сравнение каналов");
            Console.WriteLine("0. Выход");
            
            var choice = Console.ReadLine();
            
            try
            {
                switch (choice)
                {
                    case "1":
                        await ShowCurrentStatus();
                        break;
                    case "2":
                        await ShowDailyReport();
                        break;
                    case "3":
                        await ShowWeeklyStats();
                        break;
                    case "4":
                        await FindAnomalies();
                        break;
                    case "5":
                        await CompareChannels();
                        break;
                    case "0":
                        return;
                    default:
                        Console.WriteLine("Неверный выбор");
                        break;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"? Ошибка: {ex.Message}");
            }
        }
    }
    
    private async Task ShowCurrentStatus()
    {
        Console.WriteLine("\n?? ТЕКУЩЕЕ СОСТОЯНИЕ КАНАЛОВ");
        Console.WriteLine("============================");
        
        var now = DateTime.Now;
        var startTime = new DateTime(now.Year, now.Month, now.Day, now.Hour, 
            now.Minute >= 30 ? 30 : 0, 0);
        
        foreach (var channelId in _monitoredChannels)
        {
            var response = await _client.GetHalfHourDataAsync(
                channelId, startTime, startTime.AddMinutes(30));
                
            if (response.Success && response.DataPoints.Any(p => p.IsValid))
            {
                var latestData = response.DataPoints.Where(p => p.IsValid).Last();
                Console.WriteLine($"Канал {channelId}: {latestData.Value:F2} кВт*ч ({latestData.DateTime:HH:mm})");
            }
            else
            {
                Console.WriteLine($"Канал {channelId}: Нет данных");
            }
        }
    }
    
    private async Task ShowDailyReport()
    {
        Console.WriteLine("\n?? СУТОЧНЫЙ ОТЧЕТ");
        Console.WriteLine("=================");
        
        var yesterday = DateTime.Today.AddDays(-1);
        
        foreach (var channelId in _monitoredChannels)
        {
            var response = await _client.GetDailyDataAsync(
                channelId, yesterday, DateTime.Today);
                
            if (response.Success && response.DataPoints.Any(p => p.IsValid))
            {
                var dailyData = response.DataPoints.Where(p => p.IsValid).First();
                Console.WriteLine($"Канал {channelId}: {dailyData.Value:F1} кВт*ч за {yesterday:dd.MM.yyyy}");
            }
            else
            {
                Console.WriteLine($"Канал {channelId}: Нет суточных данных");
            }
        }
    }
    
    private async Task ShowWeeklyStats()
    {
        Console.WriteLine("\n?? НЕДЕЛЬНАЯ СТАТИСТИКА");
        Console.WriteLine("=======================");
        
        var weekStart = DateTime.Today.AddDays(-(int)DateTime.Today.DayOfWeek + 1);
        var weekEnd = weekStart.AddDays(7);
        
        foreach (var channelId in _monitoredChannels)
        {
            var response = await _client.GetDailyDataAsync(channelId, weekStart, weekEnd);
            
            if (response.Success && response.DataPoints.Any(p => p.IsValid))
            {
                var validData = response.DataPoints.Where(p => p.IsValid).ToList();
                var weeklyTotal = validData.Sum(p => p.Value);
                var dailyAverage = validData.Average(p => p.Value);
                
                Console.WriteLine($"Канал {channelId}:");
                Console.WriteLine($"  Всего за неделю: {weeklyTotal:F1} кВт*ч");
                Console.WriteLine($"  Среднее в день: {dailyAverage:F1} кВт*ч");
            }
            else
            {
                Console.WriteLine($"Канал {channelId}: Недостаточно данных");
            }
        }
    }
    
    private async Task FindAnomalies()
    {
        Console.WriteLine("\n?? ПОИСК АНОМАЛИЙ");
        Console.WriteLine("=================");
        
        var analyzer = new HalfHourAnalyzer(_client);
        
        foreach (var channelId in _monitoredChannels)
        {
            Console.WriteLine($"\nКанал {channelId}:");
            await analyzer.FindAnomalies(channelId, DateTime.Today.AddDays(-7), 7);
        }
    }
    
    private async Task CompareChannels()
    {
        Console.WriteLine("\n?? СРАВНЕНИЕ КАНАЛОВ");
        Console.WriteLine("====================");
        
        var yesterday = DateTime.Today.AddDays(-1);
        var channelData = new Dictionary<uint, double>();
        
        foreach (var channelId in _monitoredChannels)
        {
            var response = await _client.GetDailyDataAsync(channelId, yesterday, DateTime.Today);
            
            if (response.Success && response.DataPoints.Any(p => p.IsValid))
            {
                channelData[channelId] = response.DataPoints.Where(p => p.IsValid).First().Value;
            }
        }
        
        if (channelData.Any())
        {
            var sortedChannels = channelData.OrderByDescending(kvp => kvp.Value);
            
            Console.WriteLine($"Потребление за {yesterday:dd.MM.yyyy}:");
            foreach (var (channelId, consumption) in sortedChannels)
            {
                var percentage = (consumption / channelData.Values.Sum()) * 100;
                Console.WriteLine($"Канал {channelId}: {consumption:F1} кВт*ч ({percentage:F1}%)");
            }
        }
    }
}
```

## ?? Утилиты и вспомогательные классы

### 7. Экспорт данных в CSV

```csharp
public class DataExporter
{
    public static async Task ExportToCSV(
        NrecAccountClient client, 
        uint channelId, 
        DateTime startDate, 
        DateTime endDate, 
        string filename)
    {
        var response = await client.GetHalfHourDataAsync(channelId, startDate, endDate);
        
        if (response.Success)
        {
            using var writer = new StreamWriter(filename, false, Encoding.UTF8);
            
            // Заголовок
            await writer.WriteLineAsync("DateTime,Value,Status,IsValid,StatusDescription");
            
            // Данные
            foreach (var point in response.DataPoints)
            {
                await writer.WriteLineAsync(
                    $"{point.DateTime:yyyy-MM-dd HH:mm:ss}," +
                    $"{point.Value:F3}," +
                    $"{point.Status}," +
                    $"{point.IsValid}," +
                    $"\"{point.StatusDescription}\""
                );
            }
            
            Console.WriteLine($"? Данные экспортированы в {filename}");
            Console.WriteLine($"?? Записей: {response.DataPoints.Count}");
            Console.WriteLine($"? Валидных: {response.DataPoints.Count(p => p.IsValid)}");
        }
    }
}
```

Эти примеры демонстрируют полную мощь клиента NRECAccount для работы с энергоданными различных типов!