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

        }
    }
}