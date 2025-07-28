using NrecAccountClient.Protocol;

namespace NrecAccountClient
{
    class Program
    {
        static async Task Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            Console.WriteLine("=== КЛИЕНТ NRECAccount (.NET 8) - ФИНАЛЬНАЯ ВЕРСИЯ ===");
            Console.WriteLine();

            using var client = new NrecAccountClient();

            try
            {
                // Подключение
                Console.WriteLine("?? Подключение к серверу...");
                bool connected = client.Connect(String.IsNullOrEmpty(SD.Server) ? "localhost" : SD.Server, int.IsPositive(SD.Port) ? SD.Port : NrecProtocolConstants.DEFAULT_PORT);

                if (!connected)
                {
                    Console.WriteLine("? Не удалось подключиться к серверу");
                    return;
                }

                Console.WriteLine("? Подключение успешно");
                Console.WriteLine();

                // ДЕМОНСТРАЦИЯ: Получение реальных данных энергопотребления
                Console.WriteLine("?? ПОЛУЧЕНИЕ РЕАЛЬНЫХ ДАННЫХ ЭНЕРГОПОТРЕБЛЕНИЯ");
                Console.WriteLine("===============================================");

                await GetRealEnergyDataAsync(client);

                Console.WriteLine();
                Console.WriteLine("?? Отключение...");
                client.Disconnect();
                Console.WriteLine("? Отключение выполнено");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"?? Критическая ошибка: {ex.Message}");
                Console.WriteLine($"Стек: {ex.StackTrace}");
            }

            Console.WriteLine();
            Console.WriteLine("=== ПРОГРАММА ЗАВЕРШЕНА ===");
            Console.WriteLine("Нажмите любую клавишу для выхода...");
            Console.ReadKey();
        }

        /// <summary>
        /// Получает реальные данные энергопотребления за исторический период
        /// </summary>
        static async Task GetRealEnergyDataAsync(NrecAccountClient client)
        {
            Console.WriteLine("?? ЗАПРОС ИСТОРИЧЕСКИХ ДАННЫХ");
            Console.WriteLine("==============================");

            // Известные каналы для тестирования
            var testChannels = new uint[] { 1170, 1171, 1174, 1175, 1176 };

            // Исторические периоды когда точно есть данные
            var testPeriods = new (DateTime start, DateTime end, string description)[]
            {
                (new DateTime(2024, 8, 15, 12, 0, 0), new DateTime(2024, 8, 15, 18, 0, 0), "15 августа 2024, 12:00-18:00"),
                (new DateTime(2024, 9, 1, 0, 0, 0), new DateTime(2024, 9, 1, 12, 0, 0), "1 сентября 2024, 00:00-12:00"),
                (new DateTime(2024, 10, 25, 10, 0, 0), new DateTime(2024, 10, 25, 16, 0, 0), "25 октября 2024, 10:00-16:00"),
                (new DateTime(2024, 11, 10, 8, 0, 0), new DateTime(2024, 11, 10, 20, 0, 0), "10 ноября 2024, 08:00-20:00"),
                (new DateTime(2024, 12, 1, 0, 0, 0), new DateTime(2024, 12, 2, 0, 0, 0), "1 декабря 2024, весь день"),
                (new DateTime(2025, 1, 15, 6, 0, 0), new DateTime(2025, 1, 15, 18, 0, 0), "15 января 2025, 06:00-18:00"),
                (new DateTime(2025, 2, 10, 12, 0, 0), new DateTime(2025, 2, 11, 0, 0, 0), "10 февраля 2025, 12:00-00:00"),
                (new DateTime(2025, 3, 1, 0, 0, 0), new DateTime(2025, 3, 1, 12, 0, 0), "1 марта 2025, 00:00-12:00")
            };

            bool foundData = false;

            foreach (var channelId in testChannels)
            {
                Console.WriteLine($"\n?? ТЕСТИРУЕМ КАНАЛ {channelId}:");
                Console.WriteLine($"================================");

                foreach (var (start, end, description) in testPeriods)
                {
                    Console.WriteLine($"\n?? Период: {description}");
                    Console.WriteLine($"   ?? Запрашиваем данные для канала {channelId}...");

                    try
                    {
                        var response = await client.GetEnergyDataHistoricalAsync(channelId, start, end);

                        if (response.Success && response.DataPoints.Count > 0)
                        {
                            Console.WriteLine($"   ?? УСПЕХ! Найдены данные!");
                            Console.WriteLine($"   ?? Получено записей: {response.DataPoints.Count}");
                            Console.WriteLine($"   ? Валидных записей: {response.DataPoints.Count(p => p.IsValid)}");

                            // Показываем первые 5 записей
                            Console.WriteLine($"   ?? Первые записи:");
                            for (int i = 0; i < Math.Min(5, response.DataPoints.Count); i++)
                            {
                                var point = response.DataPoints[i];
                                var status = point.IsValid ? "?" : "??";
                                Console.WriteLine($"      {status} {point.DateTime:dd.MM.yyyy HH:mm} | {point.Value:F3} кВт*ч | {point.StatusDescription}");
                            }

                            if (response.DataPoints.Count > 5)
                            {
                                Console.WriteLine($"      ... и еще {response.DataPoints.Count - 5} записей");
                            }

                            // Статистика по данным
                            var validPoints = response.DataPoints.Where(p => p.IsValid).ToList();
                            if (validPoints.Count > 0)
                            {
                                var minValue = validPoints.Min(p => p.Value);
                                var maxValue = validPoints.Max(p => p.Value);
                                var avgValue = validPoints.Average(p => p.Value);

                                Console.WriteLine($"   ?? Статистика:");
                                Console.WriteLine($"      Min: {minValue:F3} кВт*ч");
                                Console.WriteLine($"      Max: {maxValue:F3} кВт*ч");
                                Console.WriteLine($"      Avg: {avgValue:F3} кВт*ч");
                            }

                            foundData = true;

                            // Тестируем более длительный период для этого канала
                            await TestExtendedPeriodAsync(client, channelId, start);

                            // Демонстрируем удобные методы для работы с разными типами данных
                            await DemonstrateConvenienceMethodsAsync(client, channelId, start);

                            return; // Найден рабочий канал и период, завершаем
                        }
                        else if (response.Success)
                        {
                            Console.WriteLine($"   ?? Нет данных за период {description}");
                        }
                        else
                        {
                            Console.WriteLine($"   ? Ошибка: {response.ErrorMessage}");
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"   ?? Исключение: {ex.Message}");
                    }

                    await Task.Delay(200); // Пауза между запросами
                }

                if (foundData)
                    break;
            }

            if (!foundData)
            {
                Console.WriteLine("\n?? НЕ НАЙДЕНО ДАННЫХ ЗА ИСТОРИЧЕСКИЕ ПЕРИоды");
                Console.WriteLine("============================================");
                Console.WriteLine("Возможные причины:");
                Console.WriteLine("• Данные находятся в других каналах");
                Console.WriteLine("• Период с данными отличается от ожидаемого");
                Console.WriteLine("• Проблемы с форматом запроса данных");

                // Пробуем получить информацию о доступных зонах
                await GetAvailableZonesAsync(client);
            }
        }

        /// <summary>
        /// Тестирует расширенный период для найденного рабочего канала
        /// </summary>
        static async Task TestExtendedPeriodAsync(NrecAccountClient client, uint channelId, DateTime baseDate)
        {
            Console.WriteLine($"\n?? РАСШИРЕННОЕ ТЕСТИРОВАНИЕ КАНАЛА {channelId}:");
            Console.WriteLine($"===============================================");

            // Сначала тестируем разные типы данных
            await TestDifferentDataTypesAsync(client, channelId, baseDate);

            // Затем тестируем различные длительности периодов
            var extendedPeriods = new (TimeSpan duration, string description)[]
            {
                (TimeSpan.FromHours(24), "24 часа"),
                (TimeSpan.FromDays(3), "3 дня"),
                (TimeSpan.FromDays(7), "1 неделя"),
                (TimeSpan.FromDays(30), "1 месяц")
            };

            foreach (var (duration, description) in extendedPeriods)
            {
                Console.WriteLine($"\n?? Тестируем период: {description}");
                var endDate = baseDate.Add(duration);

                try
                {
                    var response = await client.GetEnergyDataHistoricalAsync(channelId, baseDate, endDate);

                    if (response.Success && response.DataPoints.Count > 0)
                    {
                        Console.WriteLine($"   ? Успех! Получено {response.DataPoints.Count} записей за {description}");
                        Console.WriteLine($"   ?? Валидных: {response.DataPoints.Count(p => p.IsValid)}");

                        var firstPoint = response.DataPoints.FirstOrDefault();
                        var lastPoint = response.DataPoints.LastOrDefault();

                        if (firstPoint != null && lastPoint != null)
                        {
                            Console.WriteLine($"   ?? Период данных: {firstPoint.DateTime:dd.MM.yyyy HH:mm} - {lastPoint.DateTime:dd.MM.yyyy HH:mm}");
                        }
                    }
                    else if (response.Success)
                    {
                        Console.WriteLine($"   ?? Нет данных за {description}");
                    }
                    else
                    {
                        Console.WriteLine($"   ? Ошибка за {description}: {response.ErrorMessage}");
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"   ?? Исключение за {description}: {ex.Message}");
                }

                await Task.Delay(300); // Пауза между запросами
            }
        }

        /// <summary>
        /// Демонстрирует получение разных типов данных (HALF, DAY файлы и т.д.)
        /// </summary>
        static async Task TestDifferentDataTypesAsync(NrecAccountClient client, uint channelId, DateTime testDate)
        {
            Console.WriteLine("\n?? ТЕСТИРОВАНИЕ РАЗНЫХ ТИПОВ ДАННЫХ:");
            Console.WriteLine("====================================");

            var dataTypes = new (byte type, byte subtype, string description, TimeSpan duration)[]
            {
                (NrecProtocolConstants.PARAM_TYPE_HALF, NrecProtocolConstants.PARAM_HALF_VALUE, "Получасовые значения (HALF файлы)", TimeSpan.FromHours(12)),
                (NrecProtocolConstants.PARAM_TYPE_DAY, NrecProtocolConstants.PARAM_DAY_VALUE, "Суточные значения (DAY файлы)", TimeSpan.FromDays(5)),
                (NrecProtocolConstants.PARAM_TYPE_MIN, NrecProtocolConstants.PARAM_MIN_VALUE, "Минутные значения", TimeSpan.FromHours(2)),
                (NrecProtocolConstants.PARAM_TYPE_HALF, NrecProtocolConstants.PARAM_HALF_MIN, "Получасовые минимумы (HALF)", TimeSpan.FromHours(6)),
                (NrecProtocolConstants.PARAM_TYPE_HALF, NrecProtocolConstants.PARAM_HALF_MAX, "Получасовые максимумы (HALF)", TimeSpan.FromHours(6)),
                (NrecProtocolConstants.PARAM_TYPE_DAY, NrecProtocolConstants.PARAM_DAY_SUM, "Суточные суммы (DAY)", TimeSpan.FromDays(3)),
                (NrecProtocolConstants.PARAM_TYPE_MONTH, 1, "Месячные данные", TimeSpan.FromDays(60))
            };

            foreach (var (type, subtype, description, duration) in dataTypes)
            {
                Console.WriteLine($"\n?? Тестируем: {description}");
                Console.WriteLine($"   ?? Тип данных: {NrecAccountClient.GetDataTypeDescription(type)}");
                Console.WriteLine($"   ?? Подтип: {NrecAccountClient.GetDataSubtypeDescription(subtype)}");

                try
                {
                    var endDate = testDate.Add(duration);

                    var response = await client.GetEnergyDataByTypeAsync(channelId, testDate, endDate, type, subtype);

                    if (response.Success && response.DataPoints.Count > 0)
                    {
                        Console.WriteLine($"   ?? УСПЕХ! Получено {response.DataPoints.Count} записей");
                        Console.WriteLine($"   ? Валидных: {response.DataPoints.Count(p => p.IsValid)}");

                        // Показываем первые 3 записи
                        for (int i = 0; i < Math.Min(3, response.DataPoints.Count); i++)
                        {
                            var point = response.DataPoints[i];
                            var status = point.IsValid ? "?" : "??";
                            Console.WriteLine($"      {status} {point.DateTime:dd.MM.yyyy HH:mm} | {point.Value:F3} кВт*ч | {point.StatusDescription}");
                        }

                        // Статистика для валидных данных
                        var validPoints = response.DataPoints.Where(p => p.IsValid).ToList();
                        if (validPoints.Count > 0)
                        {
                            var minValue = validPoints.Min(p => p.Value);
                            var maxValue = validPoints.Max(p => p.Value);
                            var avgValue = validPoints.Average(p => p.Value);

                            Console.WriteLine($"   ?? Статистика:");
                            Console.WriteLine($"      Min: {minValue:F3} кВт*ч | Max: {maxValue:F3} кВт*ч | Avg: {avgValue:F3} кВт*ч");
                        }

                        // Если это успешный тип данных, тестируем другие подтипы
                        if (type == NrecProtocolConstants.PARAM_TYPE_HALF || type == NrecProtocolConstants.PARAM_TYPE_DAY)
                        {
                            await TestSubtypesForDataTypeAsync(client, channelId, testDate, endDate, type, description);
                        }
                    }
                    else if (response.Success)
                    {
                        Console.WriteLine($"   ?? Нет данных для типа: {description}");
                    }
                    else
                    {
                        Console.WriteLine($"   ? Ошибка: {response.ErrorMessage}");
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"   ?? Исключение: {ex.Message}");
                }

                await Task.Delay(400); // Пауза между запросами
            }
        }

        /// <summary>
        /// Тестирует все подтипы для успешного типа данных
        /// </summary>
        static async Task TestSubtypesForDataTypeAsync(NrecAccountClient client, uint channelId, DateTime startDate, DateTime endDate, byte dataType, string dataTypeDescription)
        {
            Console.WriteLine($"\n   ?? Тестируем все подтипы для {dataTypeDescription}:");

            var subtypes = new byte[] { 1, 2, 3, 4, 5 }; // VALUE, MIN, MAX, AVER, SUM

            foreach (var subtype in subtypes)
            {
                try
                {
                    var response = await client.GetEnergyDataByTypeAsync(channelId, startDate, endDate, dataType, subtype);

                    if (response.Success && response.DataPoints.Count > 0)
                    {
                        var validCount = response.DataPoints.Count(p => p.IsValid);
                        Console.WriteLine($"      ? Подтип {NrecAccountClient.GetDataSubtypeDescription(subtype)}: {response.DataPoints.Count} записей ({validCount} валидных)");

                        // Показываем первую валидную запись
                        var firstValid = response.DataPoints.FirstOrDefault(p => p.IsValid);
                        if (firstValid != null)
                        {
                            Console.WriteLine($"         Пример: {firstValid.DateTime:dd.MM HH:mm} = {firstValid.Value:F3} кВт*ч");
                        }
                    }
                    else if (response.Success)
                    {
                        Console.WriteLine($"      ?? Подтип {NrecAccountClient.GetDataSubtypeDescription(subtype)}: нет данных");
                    }
                    else
                    {
                        Console.WriteLine($"      ? Подтип {NrecAccountClient.GetDataSubtypeDescription(subtype)}: ошибка");
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"      ?? Подтип {subtype}: исключение - {ex.Message}");
                }

                await Task.Delay(200); // Короткая пауза между подтипами
            }
        }

        /// <summary>
        /// Получает информацию о доступных зонах системы
        /// </summary>
        static async Task GetAvailableZonesAsync(NrecAccountClient client)
        {
            Console.WriteLine("\n?? ПОЛУЧЕНИЕ ИНФОРМАЦИИ О ЗОНАХ СИСТЕМЫ:");
            Console.WriteLine("=========================================");

            try
            {
                var zonesInfo = await client.GetSystemZonesAsync();
                if (zonesInfo.Success)
                {
                    Console.WriteLine("? Информация о зонах получена успешно!");
                    Console.WriteLine($"?? Размер данных: {zonesInfo.RawData?.Length ?? 0} байт");

                    if (zonesInfo.RawData != null && zonesInfo.RawData.Length > 0)
                    {
                        Console.WriteLine($"?? Первые байты: {BitConverter.ToString(zonesInfo.RawData.Take(32).ToArray())}...");

                        // Пробуем интерпретировать данные зон
                        await AnalyzeZonesDataAsync(zonesInfo.RawData);
                    }
                }
                else
                {
                    Console.WriteLine($"? Ошибка получения зон: {zonesInfo.ErrorMessage}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"?? Исключение при получении зон: {ex.Message}");
            }
        }

        /// <summary>
        /// Анализирует данные зон системы
        /// </summary>
        static async Task AnalyzeZonesDataAsync(byte[] zonesData)
        {
            Console.WriteLine("\n?? АНАЛИЗ ДАННЫХ ЗОН:");
            Console.WriteLine("====================");

            if (zonesData.Length >= 4)
            {
                var zoneCount = BitConverter.ToUInt32(zonesData, 0);
                Console.WriteLine($"?? Количество зон: {zoneCount}");

                if (zoneCount > 0 && zoneCount < 100) // Разумное ограничение
                {
                    var offset = 4;
                    for (int i = 0; i < Math.Min(zoneCount, 10); i++)
                    {
                        if (offset + 64 <= zonesData.Length) // Предполагаем 64 байта на зону
                        {
                            var zoneData = new byte[64];
                            Array.Copy(zonesData, offset, zoneData, 0, 64);

                            Console.WriteLine($"?? Зона {i + 1}:");
                            Console.WriteLine($"   Данные: {BitConverter.ToString(zoneData.Take(16).ToArray())}...");

                            // Пробуем найти текстовые данные
                            var textData = System.Text.Encoding.Default.GetString(zoneData).TrimEnd('\0');
                            if (!string.IsNullOrEmpty(textData) && textData.Length > 2)
                            {
                                Console.WriteLine($"   Текст: {textData.Substring(0, Math.Min(textData.Length, 32))}");
                            }

                            offset += 64;
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Демонстрирует использование удобных методов для работы с конкретными типами данных
        /// </summary>
        static async Task DemonstrateConvenienceMethodsAsync(NrecAccountClient client, uint channelId, DateTime testDate)
        {
            Console.WriteLine("\n?? ДЕМОНСТРАЦИЯ УДОБНЫХ МЕТОДОВ:");
            Console.WriteLine("================================");

            // 1. Получасовые данные (HALF файлы)
            Console.WriteLine("\n?? Получасовые данные (HALF файлы):");
            try
            {
                var halfHourData = await client.GetHalfHourDataAsync(channelId, testDate, testDate.AddHours(12));
                if (halfHourData.Success && halfHourData.DataPoints.Count > 0)
                {
                    Console.WriteLine($"   ? Получено {halfHourData.DataPoints.Count} получасовых записей");
                    var validPoints = halfHourData.DataPoints.Where(p => p.IsValid).ToList();
                    Console.WriteLine($"   ?? Валидных: {validPoints.Count}");

                    if (validPoints.Count > 0)
                    {
                        Console.WriteLine($"   ?? Первая запись: {validPoints[0].DateTime:dd.MM.yyyy HH:mm} = {validPoints[0].Value:F3} кВт*ч");
                    }
                }
                else
                {
                    Console.WriteLine("   ?? Получасовые данные недоступны");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"   ? Ошибка получасовых данных: {ex.Message}");
            }

            // 2. Суточные данные (DAY файлы)
            Console.WriteLine("\n?? Суточные данные (DAY файлы):");
            try
            {
                var dailyData = await client.GetDailyDataAsync(channelId, testDate, testDate.AddDays(7));
                if (dailyData.Success && dailyData.DataPoints.Count > 0)
                {
                    Console.WriteLine($"   ? Получено {dailyData.DataPoints.Count} суточных записей");
                    var validPoints = dailyData.DataPoints.Where(p => p.IsValid).ToList();
                    Console.WriteLine($"   ?? Валидных: {validPoints.Count}");

                    if (validPoints.Count > 0)
                    {
                        Console.WriteLine($"   ?? Первая запись: {validPoints[0].DateTime:dd.MM.yyyy} = {validPoints[0].Value:F3} кВт*ч");

                        // Показываем статистику для суточных данных
                        var totalConsumption = validPoints.Sum(p => p.Value);
                        var avgDaily = validPoints.Average(p => p.Value);
                        Console.WriteLine($"   ?? Общее потребление за период: {totalConsumption:F3} кВт*ч");
                        Console.WriteLine($"   ?? Среднее суточное потребление: {avgDaily:F3} кВт*ч");
                    }
                }
                else
                {
                    Console.WriteLine("   ?? Суточные данные недоступны");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"   ? Ошибка суточных данных: {ex.Message}");
            }

            // 3. Минутные данные
            Console.WriteLine("\n?? Минутные данные:");
            try
            {
                var minuteData = await client.GetMinuteDataAsync(channelId, testDate, testDate.AddHours(2));
                if (minuteData.Success && minuteData.DataPoints.Count > 0)
                {
                    Console.WriteLine($"   ? Получено {minuteData.DataPoints.Count} минутных записей");
                    var validPoints = minuteData.DataPoints.Where(p => p.IsValid).ToList();
                    Console.WriteLine($"   ?? Валидных: {validPoints.Count}");

                    if (validPoints.Count > 0)
                    {
                        Console.WriteLine($"   ?? Первая запись: {validPoints[0].DateTime:dd.MM.yyyy HH:mm} = {validPoints[0].Value:F3} кВт*ч");
                    }
                }
                else
                {
                    Console.WriteLine("   ?? Минутные данные недоступны");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"   ? Ошибка минутных данных: {ex.Message}");
            }

            // 4. Сравнение разных типов значений для получасовых данных
            Console.WriteLine("\n?? Сравнение типов значений (HALF данные):");
            var valueTypes = new (byte type, string name)[]
            {
                (NrecProtocolConstants.PARAM_HALF_VALUE, "Значения"),
                (NrecProtocolConstants.PARAM_HALF_MIN, "Минимумы"),
                (NrecProtocolConstants.PARAM_HALF_MAX, "Максимумы"),
                (NrecProtocolConstants.PARAM_HALF_AVER, "Средние"),
                (NrecProtocolConstants.PARAM_HALF_SUM, "Суммы")
            };

            foreach (var (type, name) in valueTypes)
            {
                try
                {
                    var data = await client.GetHalfHourDataAsync(channelId, testDate, testDate.AddHours(6), type);
                    if (data.Success && data.DataPoints.Count > 0)
                    {
                        var validCount = data.DataPoints.Count(p => p.IsValid);
                        var firstValid = data.DataPoints.FirstOrDefault(p => p.IsValid);
                        if (firstValid != null)
                        {
                            Console.WriteLine($"   ? {name}: {validCount} записей, пример: {firstValid.Value:F3} кВт*ч");
                        }
                        else
                        {
                            Console.WriteLine($"   ?? {name}: {data.DataPoints.Count} записей, но нет валидных данных");
                        }
                    }
                    else
                    {
                        Console.WriteLine($"   ? {name}: нет данных");
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"   ?? {name}: ошибка - {ex.Message}");
                }

                await Task.Delay(200);
            }
        }
    }
}