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

            string server = "localhost";
            int port = 7120;

            DateTime startTime = new DateTime(2024, 08, 15, 13, 30, 0);
            DateTime endTime = new DateTime(2024, 08, 15, 13, 30, 0);
            uint channelId = 1170;

            using var client = new NrecAccountClient();

            try
            {
                // Подключение
                Console.WriteLine("?? Подключение к серверу " + server + ": " + port.ToString() + " ...");
                bool connected = client.Connect(server, port);

                if (!connected)
                {
                    Console.WriteLine("? Не удалось подключиться к серверу");
                    return;
                }

                Console.WriteLine("? Подключение успешно");
                Console.WriteLine();

            }
            catch (Exception ex)
            {
                Console.WriteLine($"?? Критическая ошибка: {ex.Message}");
                Console.WriteLine($"Стек: {ex.StackTrace}");
            }



            try
            {

                // ДЕМОНСТРАЦИЯ: Получение реальных данных энергопотребления
                Console.WriteLine("?? ПОЛУЧЕНИЕ минутных данных по каналу " + channelId.ToString() + " с " + startTime.ToString() + " по " + endTime.ToString());
                Console.WriteLine("===============================================");

                EnergyDataResponse response = await client.GetEnergyDataByTypeAsync(
                      channelId
                      , startTime
                      , endTime
                      , NrecProtocolConstants.PARAM_TYPE_MIN,
                        NrecProtocolConstants.PARAM_MIN_VALUE
                        );

                if (response == null)
                {
                    Console.WriteLine($"!!! Пустой ответ");
                }
                else
                {
                    Console.WriteLine($"== Ответ ==");

                    Console.WriteLine("Успешность: " + (response.Success ? "Да" : "НЕТ"));
                    Console.WriteLine("Ошибка: " + (String.IsNullOrEmpty(response.ErrorMessage) ? "НЕТ" : response.ErrorMessage));

                    Console.WriteLine("--> Начало списка полученных данных: ");
                    if (response.DataPoints != null && response.DataPoints.Count() >= 0)
                    {
                        foreach (var dataPoint in response.DataPoints)
                        {
                            Console.WriteLine();

                            Console.WriteLine("Дата: " + dataPoint.DateTime.ToString());
                            Console.WriteLine("Значение: " + dataPoint.Value.ToString());
                            Console.WriteLine("Канал: " + dataPoint.ChannelId.ToString());
                            Console.WriteLine("Валидность данных: " + (dataPoint.IsValid ? "Валидны" : "!!! НЕ ВАЛИДНЫ !!!"));
                            Console.WriteLine("Статус: " + dataPoint.Status.ToString());
                            Console.WriteLine("Описание статуса: " + dataPoint.StatusDescription);

                            Console.WriteLine("<-- Конец списка полученных данных");
                        }
                    }
                    else
                    {
                        Console.WriteLine("!!! ДАННЫХ НЕ ПОЛУЧЕНО !!!");
                    }
                }

            }
            catch (Exception ex)
            {
                Console.WriteLine($"?? Критическая ошибка: {ex.Message}");
                Console.WriteLine($"Стек: {ex.StackTrace}");
            }



            try
            {

                // ДЕМОНСТРАЦИЯ: Получение реальных данных энергопотребления
                Console.WriteLine("?? ПОЛУЧЕНИЕ получасовых данных по каналу " + channelId.ToString() + " с " + startTime.ToString() + " по " + endTime.ToString());
                Console.WriteLine("===============================================");

                EnergyDataResponse response = await client.GetEnergyDataByTypeAsync(
                      channelId
                      , startTime
                      , endTime
                      , NrecProtocolConstants.PARAM_TYPE_HALF,
                        NrecProtocolConstants.PARAM_HALF_VALUE
                        );

                if (response == null)
                {
                    Console.WriteLine($"!!! Пустой ответ");
                }
                else
                {
                    Console.WriteLine($"== Ответ ==");

                    Console.WriteLine("Успешность: " + (response.Success ? "Да" : "НЕТ"));
                    Console.WriteLine("Ошибка: " + (String.IsNullOrEmpty(response.ErrorMessage) ? "НЕТ" : response.ErrorMessage));

                    Console.WriteLine("--> Начало списка полученных данных: ");
                    if (response.DataPoints != null && response.DataPoints.Count() >= 0)
                    {
                        foreach (var dataPoint in response.DataPoints)
                        {
                            Console.WriteLine();

                            Console.WriteLine("Дата: " + dataPoint.DateTime.ToString());
                            Console.WriteLine("Значение: " + dataPoint.Value.ToString());
                            Console.WriteLine("Канал: " + dataPoint.ChannelId.ToString());
                            Console.WriteLine("Валидность данных: " + (dataPoint.IsValid ? "Валидны" : "!!! НЕ ВАЛИДНЫ !!!"));
                            Console.WriteLine("Статус: " + dataPoint.Status.ToString());
                            Console.WriteLine("Описание статуса: " + dataPoint.StatusDescription);

                            Console.WriteLine("<-- Конец списка полученных данных");
                        }
                    }
                    else
                    {
                        Console.WriteLine("!!! ДАННЫХ НЕ ПОЛУЧЕНО !!!");
                    }
                }

            }
            catch (Exception ex)
            {
                Console.WriteLine($"?? Критическая ошибка: {ex.Message}");
                Console.WriteLine($"Стек: {ex.StackTrace}");
            }




            try
            {

                Console.WriteLine("?? ПОЛУЧЕНИЕ суточных данных по каналу " + channelId.ToString() + " с " + startTime.ToString() + " по " + endTime.ToString());
                Console.WriteLine("===============================================");

                EnergyDataResponse response = await client.GetEnergyDataByTypeAsync(
                      channelId
                      , startTime
                      , endTime
                      , NrecProtocolConstants.PARAM_TYPE_DAY,
                        NrecProtocolConstants.PARAM_DAY_VALUE
                        );

                if (response == null)
                {
                    Console.WriteLine($"!!! Пустой ответ");
                }
                else
                {
                    Console.WriteLine($"== Ответ ==");

                    Console.WriteLine("Успешность: " + (response.Success ? "Да" : "НЕТ"));
                    Console.WriteLine("Ошибка: " + (String.IsNullOrEmpty(response.ErrorMessage) ? "НЕТ" : response.ErrorMessage));

                    Console.WriteLine("--> Начало списка полученных данных: ");
                    if (response.DataPoints != null && response.DataPoints.Count() >= 0)
                    {
                        foreach (var dataPoint in response.DataPoints)
                        {
                            Console.WriteLine();

                            Console.WriteLine("Дата: " + dataPoint.DateTime.ToString());
                            Console.WriteLine("Значение: " + dataPoint.Value.ToString());
                            Console.WriteLine("Канал: " + dataPoint.ChannelId.ToString());
                            Console.WriteLine("Валидность данных: " + (dataPoint.IsValid ? "Валидны" : "!!! НЕ ВАЛИДНЫ !!!"));
                            Console.WriteLine("Статус: " + dataPoint.Status.ToString());
                            Console.WriteLine("Описание статуса: " + dataPoint.StatusDescription);

                            Console.WriteLine("<-- Конец списка полученных данных");
                        }
                    }
                    else
                    {
                        Console.WriteLine("!!! ДАННЫХ НЕ ПОЛУЧЕНО !!!");
                    }
                }

            }
            catch (Exception ex)
            {
                Console.WriteLine($"?? Критическая ошибка: {ex.Message}");
                Console.WriteLine($"Стек: {ex.StackTrace}");
            }

            try
            {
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

    }
}