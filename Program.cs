using NrecAccountClient.Protocol;

namespace NrecAccountClient
{
    class Program
    {
        static async Task Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            Console.WriteLine("=== КЛИЕНТ NRECAccount (.NET 8) ===");
            Console.WriteLine();

            string server = "localhost";
            int port = 7120;

            DateTime startTime = new DateTime(2024, 08, 15, 13, 30, 0);
            DateTime endTime = new DateTime(2024, 08, 16, 13, 30, 0);
            uint channelId = 1496;

            using var client = new NrecAccountClient(server, port);

            try
            {
                // Подключение
                Console.WriteLine("?? Подключение к серверу " + server + ": " + port.ToString() + " ...");
                bool connected = client.Connect();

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
                // ДЕМОНСТРАЦИЯ получения получасовых данных
                Console.WriteLine("===============================================");
                Console.WriteLine("?? ПОЛУЧЕНИЕ получасовых данных по каналу " + channelId.ToString() + " с " + startTime.ToString() + " по " + endTime.ToString());
                Console.WriteLine("===============================================");

                List<EnergyDataResponse> response = await client.GetHalfHourEnergyDataAsync(channelId, startTime, endTime);

                if (response == null)
                {
                    Console.WriteLine($"!!! Пустой ответ");
                }
                else
                {
                    Console.WriteLine($"== Ответ ==");

                    Console.WriteLine("--> Начало списка полученных данных: ");

                    if (response != null && response.Count() >= 0)
                    {
                        foreach (var energyDataResponse in response)
                        {
                            Console.WriteLine("----");

                            Console.WriteLine("Успешность: " + (energyDataResponse.Success ? "Да" : "НЕТ"));
                            Console.WriteLine("Ошибка: " + (String.IsNullOrEmpty(energyDataResponse.ErrorMessage) ? "НЕТ" : energyDataResponse.ErrorMessage));

                            foreach (var dataPoints in energyDataResponse.DataPoints)
                            {
                                Console.WriteLine("Дата: " + dataPoints.DateTime.ToString() + " - " + dataPoints.DateTime.AddMinutes(30).ToString());
                                Console.WriteLine("Значение: " + dataPoints.Value.ToString());
                                Console.WriteLine("Канал: " + dataPoints.ChannelId.ToString());
                                Console.WriteLine("Валидность данных: " + (dataPoints.IsValid ? "Валидны" : "!!! НЕ ВАЛИДНЫ !!!"));
                                Console.WriteLine("Статус: " + dataPoints.Status.ToString());
                                Console.WriteLine("Описание статуса: " + dataPoints.StatusDescription);
                            }
                            Console.WriteLine("----");
                        }
                    }
                    else
                    {
                        Console.WriteLine("!!! ДАННЫХ НЕ ПОЛУЧЕНО !!!");
                    }
                    Console.WriteLine("<-- Конец списка полученных данных");
                }

            }
            catch (Exception ex)
            {
                Console.WriteLine($"?? Критическая ошибка: {ex.Message}");
                Console.WriteLine($"Стек: {ex.StackTrace}");
            }



            startTime = new DateTime(2024, 08, 01, 0, 0, 0);
            endTime = new DateTime(2024, 08, 15, 0, 0, 0);

            // ДЕМОНСТРАЦИЯ получения суточных данных
            Console.WriteLine("");
            Console.WriteLine("===============================================");
            Console.WriteLine("?? ПОЛУЧЕНИЕ суточных данных по каналу " + channelId.ToString() + " с " + startTime.ToString() + " по " + endTime.ToString());
            Console.WriteLine("===============================================");

            try
            {
                List<EnergyDataResponse> response = await client.GetDayEnergyDataAsync(channelId, startTime, endTime);
                if (response == null)
                {
                    Console.WriteLine($"!!! Пустой ответ");
                }
                else
                {
                    Console.WriteLine($"== Ответ ==");

                    Console.WriteLine("--> Начало списка полученных данных: ");

                    if (response != null && response.Count() >= 0)
                    {
                        foreach (var energyDataResponse in response)
                        {
                            Console.WriteLine("----");

                            Console.WriteLine("Успешность: " + (energyDataResponse.Success ? "Да" : "НЕТ"));
                            Console.WriteLine("Ошибка: " + (String.IsNullOrEmpty(energyDataResponse.ErrorMessage) ? "НЕТ" : energyDataResponse.ErrorMessage));

                            foreach (var dataPoints in energyDataResponse.DataPoints)
                            {
                                Console.WriteLine("Дата: " + dataPoints.DateTime.ToString() + " - " + dataPoints.DateTime.AddDays(1).ToString());
                                Console.WriteLine("Значение: " + dataPoints.Value.ToString());
                                Console.WriteLine("Канал: " + dataPoints.ChannelId.ToString());
                                Console.WriteLine("Валидность данных: " + (dataPoints.IsValid ? "Валидны" : "!!! НЕ ВАЛИДНЫ !!!"));
                                Console.WriteLine("Статус: " + dataPoints.Status.ToString());
                                Console.WriteLine("Описание статуса: " + dataPoints.StatusDescription);
                            }
                            Console.WriteLine("----");
                        }
                    }
                    else
                    {
                        Console.WriteLine("!!! ДАННЫХ НЕ ПОЛУЧЕНО !!!");
                    }
                    Console.WriteLine("<-- Конец списка полученных данных");
                }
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