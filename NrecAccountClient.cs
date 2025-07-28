using NrecAccountClient.Protocol;
using System.Net.Sockets;
using System.Runtime.InteropServices;

namespace NrecAccountClient
{
    /// <summary>
    /// Клиент для взаимодействия с сервером NRECAccount
    /// Реализует протокол обмена данными для получения показаний энергопотребления
    /// </summary>
    public class NrecAccountClient : IDisposable
    {
        private TcpClient? _tcpClient;
        private NetworkStream? _stream;
        private bool _disposed = false;
        private ushort _requestId = 1;

        /// <summary>
        /// Подключается к серверу NRECAccount
        /// </summary>
        /// <param name="host">Адрес сервера</param>
        /// <param name="port">Порт сервера</param>
        /// <returns>true в случае успешного подключения</returns>
        public bool Connect(string host, int port)
        {
            try
            {
                Disconnect();

                _tcpClient = new TcpClient();
                _tcpClient.Connect(host, port);
                _stream = _tcpClient.GetStream();

                Console.WriteLine($"? Успешно подключен к серверу {host}:{port}");
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"? Ошибка подключения к серверу {host}:{port}: {ex.Message}");
                Disconnect();
                return false;
            }
        }

        /// <summary>
        /// Закрывает подключение к серверу
        /// </summary>
        public void Disconnect()
        {
            try
            {
                _stream?.Close();
                _tcpClient?.Close();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"?? Ошибка при закрытии соединения: {ex.Message}");
            }
            finally
            {
                _stream = null;
                _tcpClient = null;
            }
        }

        /// <summary>
        /// РАСШИРЕННАЯ ДИАГНОСТИКА: Пошаговое тестирование протокола
        /// </summary>
        public async Task<bool> ExtendedDiagnosticsAsync()
        {
            if (_stream == null)
                return false;

            Console.WriteLine("?? РАСШИРЕННАЯ ДИАГНОСТИКА: Пошаговое тестирование");
            Console.WriteLine("==================================================");

            try
            {
                // ТЕСТ 1: Отправляем только пустой заголовок
                Console.WriteLine("\n?? ТЕСТ 1: Пустой заголовок ACCOUNT");
                var emptyAccountHeader = new NrecSockHeader
                {
                    Ident = NrecProtocolConstants.ACCOUNT_IDENTIFIER, // 0x9274
                    Oper = 0x0000, // Пустая операция
                    Length = 0,
                    HResult = 0,
                    Crc = 0,
                    Sum = 0
                };
                emptyAccountHeader.Sum = CalculateHeaderSum(emptyAccountHeader);

                var test1Result = await TestSingleHeaderAsync(emptyAccountHeader, "Пустой ACCOUNT заголовок");
                if (!test1Result)
                {
                    Console.WriteLine("? ТЕСТ 1 ПРОВАЛИЛСЯ: Сервер отвергает даже пустой ACCOUNT заголовок");

                    // ТЕСТ 2: Отправляем пустой заголовок COMMON
                    Console.WriteLine("\n?? ТЕСТ 2: Пустой заголовок COMMON");
                    var emptyCommonHeader = new NrecSockHeader
                    {
                        Ident = 0x9271, // COMMON
                        Oper = 0x0000,
                        Length = 0,
                        HResult = 0,
                        Crc = 0,
                        Sum = 0
                    };
                    emptyCommonHeader.Sum = CalculateHeaderSum(emptyCommonHeader);

                    var test2Result = await TestSingleHeaderAsync(emptyCommonHeader, "Пустой COMMON заголовок");
                    if (!test2Result)
                    {
                        Console.WriteLine("? ТЕСТ 2 ПРОВАЛИЛСЯ: Сервер отвергает любые заголовки");
                        return await TestRawConnectionAsync();
                    }
                    else
                    {
                        Console.WriteLine("? ТЕСТ 2 ПРОШЕЛ: COMMON заголовки принимаются!");
                        return await TestCommonOperationsAsync();
                    }
                }
                else
                {
                    Console.WriteLine("? ТЕСТ 1 ПРОШЕЛ: ACCOUNT заголовки принимаются!");
                    return await TestAccountOperationsAsync();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"? Критическая ошибка диагностики: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Тестирует отправку одного заголовка
        /// </summary>
        private async Task<bool> TestSingleHeaderAsync(NrecSockHeader header, string description)
        {
            try
            {
                // Создаем новое подключение для чистоты теста
                Disconnect();
                if (!Connect(String.IsNullOrEmpty(SD.Server) ? "localhost" : SD.Server, int.IsPositive(SD.Port) ? SD.Port : NrecProtocolConstants.DEFAULT_PORT))
                {
                    return false;
                }

                Console.WriteLine($"?? Отправляем: {description}");
                Console.WriteLine($"   Ident: 0x{header.Ident:X4}, Oper: 0x{header.Oper:X4}, Length: {header.Length}");

                var headerBytes = StructureToBytes(header);
                await _stream.WriteAsync(headerBytes, 0, headerBytes.Length);

                // Ждем короткое время
                await Task.Delay(500);

                // Проверяем состояние соединения
                var isConnected = _tcpClient?.Connected == true;
                Console.WriteLine($"?? Состояние соединения: {(isConnected ? "Активно" : "Разорвано")}");

                return isConnected;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"? Ошибка: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Тестирует различные COMMON операции
        /// </summary>
        private async Task<bool> TestCommonOperationsAsync()
        {
            Console.WriteLine("\n?? ТЕСТИРОВАНИЕ COMMON ОПЕРАЦИЙ");
            Console.WriteLine("================================");

            // Тестируем разные операции COMMON
            var commonOps = new ushort[] { 1, 2, 3, 4, 5, 0x2001, 0x2002, 0x2003 };

            foreach (var op in commonOps)
            {
                Console.WriteLine($"\n?? Тестируем COMMON операцию: 0x{op:X4}");

                try
                {
                    var header = new NrecSockHeader
                    {
                        Ident = 0x9271,
                        Oper = op,
                        Length = 0,
                        HResult = 0,
                        Crc = 0,
                        Sum = 0
                    };
                    header.Sum = CalculateHeaderSum(header);

                    var success = await TestSingleHeaderAsync(header, $"COMMON операция 0x{op:X4}");
                    if (success)
                    {
                        Console.WriteLine($"? COMMON операция 0x{op:X4} принята!");

                        // Пробуем добавить данные к этой операции
                        await TestCommonWithDataAsync(op);
                        return true;
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"? Ошибка при тестировании операции 0x{op:X4}: {ex.Message}");
                }
            }

            return false;
        }

        /// <summary>
        /// Тестирует различные ACCOUNT операции
        /// </summary>
        private async Task<bool> TestAccountOperationsAsync()
        {
            Console.WriteLine("\n?? ТЕСТИРОВАНИЕ ACCOUNT ОПЕРАЦИЙ");
            Console.WriteLine("=================================");

            // Тестируем разные операции ACCOUNT
            var accountOps = new ushort[] { 1, 2, 3, 4, 5, 6, 0x2001, 0x2002, 0x2003, 0x2004, 0x2005, 0x2006 };

            foreach (var op in accountOps)
            {
                Console.WriteLine($"\n?? Тестируем ACCOUNT операцию: 0x{op:X4}");

                try
                {
                    var header = new NrecSockHeader
                    {
                        Ident = NrecProtocolConstants.ACCOUNT_IDENTIFIER,
                        Oper = op,
                        Length = 0,
                        HResult = 0,
                        Crc = 0,
                        Sum = 0
                    };
                    header.Sum = CalculateHeaderSum(header);

                    var success = await TestSingleHeaderAsync(header, $"ACCOUNT операция 0x{op:X4}");
                    if (success)
                    {
                        Console.WriteLine($"? ACCOUNT операция 0x{op:X4} принята!");

                        // Пробуем добавить данные к этой операции
                        await TestAccountWithDataAsync(op);
                        return true;
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"? Ошибка при тестировании операции 0x{op:X4}: {ex.Message}");
                }
            }

            return false;
        }

        /// <summary>
        /// Тестирует COMMON операцию с данными
        /// </summary>
        private async Task<bool> TestCommonWithDataAsync(ushort operation)
        {
            Console.WriteLine($"\n?? ТЕСТИРУЕМ COMMON 0x{operation:X4} С ДАННЫМИ");

            try
            {
                // Создаем минимальные данные COMMON запроса
                var commonData = new byte[4]; // Просто 4 байта
                BitConverter.GetBytes((uint)0xFFFFFFFF).CopyTo(commonData, 0);

                var header = new NrecSockHeader
                {
                    Ident = 0x9271,
                    Oper = operation,
                    Length = (uint)commonData.Length,
                    HResult = 0,
                    Crc = CalculateModbusCrc(commonData),
                    Sum = 0
                };
                header.Sum = CalculateHeaderSum(header);

                // Создаем новое подключение
                Disconnect();
                if (!Connect(String.IsNullOrEmpty(SD.Server) ? "localhost" : SD.Server, int.IsPositive(SD.Port) ? SD.Port : NrecProtocolConstants.DEFAULT_PORT))
                {
                    return false;
                }

                Console.WriteLine($"?? Отправляем COMMON 0x{operation:X4} с данными ({commonData.Length} байт)");

                var headerBytes = StructureToBytes(header);
                await _stream.WriteAsync(headerBytes, 0, headerBytes.Length);
                await _stream.WriteAsync(commonData, 0, commonData.Length);

                // Проверяем, есть ли ответ
                await Task.Delay(1000);

                if (_stream.DataAvailable)
                {
                    Console.WriteLine("? Сервер прислал ответ!");

                    // Читаем ответ
                    var responseHeader = new byte[16];
                    await _stream.ReadAsync(responseHeader, 0, 16);
                    Console.WriteLine($"?? Ответ: {BitConverter.ToString(responseHeader)}");

                    return true;
                }
                else
                {
                    Console.WriteLine("?? Ответ не получен, но соединение живо");
                }

                return _tcpClient?.Connected == true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"? Ошибка: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Тестирует ACCOUNT операцию с данными
        /// </summary>
        private async Task<bool> TestAccountWithDataAsync(ushort operation)
        {
            Console.WriteLine($"\n?? ТЕСТИРУЕМ ACCOUNT 0x{operation:X4} С ДАНними");

            try
            {
                // Создаем минимальные данные ACCOUNT запроса
                var accountData = new byte[4]; // Просто ID канала
                BitConverter.GetBytes((uint)1170).CopyTo(accountData, 0);

                var header = new NrecSockHeader
                {
                    Ident = NrecProtocolConstants.ACCOUNT_IDENTIFIER,
                    Oper = operation,
                    Length = (uint)accountData.Length,
                    HResult = 0,
                    Crc = CalculateModbusCrc(accountData),
                    Sum = 0
                };
                header.Sum = CalculateHeaderSum(header);

                // Создаем новое подключение
                Disconnect();
                if (!Connect(String.IsNullOrEmpty(SD.Server) ? "localhost" : SD.Server, int.IsPositive(SD.Port) ? SD.Port : NrecProtocolConstants.DEFAULT_PORT))
                {
                    return false;
                }

                Console.WriteLine($"?? Отправляем ACCOUNT 0x{operation:X4} с данными ({accountData.Length} байт)");

                var headerBytes = StructureToBytes(header);
                await _stream.WriteAsync(headerBytes, 0, headerBytes.Length);
                await _stream.WriteAsync(accountData, 0, accountData.Length);

                // Проверяем, есть ли ответ
                await Task.Delay(1000);

                if (_stream.DataAvailable)
                {
                    Console.WriteLine("? Сервер прислал ответ!");

                    // Читаем ответ
                    var responseHeader = new byte[16];
                    await _stream.ReadAsync(responseHeader, 0, 16);
                    Console.WriteLine($"?? Ответ: {BitConverter.ToString(responseHeader)}");

                    return true;
                }
                else
                {
                    Console.WriteLine("?? Ответ не получен, но соединение живо");
                }

                return _tcpClient?.Connected == true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"? Ошибка: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Тестирует сырое соединение без протокола
        /// </summary>
        private async Task<bool> TestRawConnectionAsync()
        {
            Console.WriteLine("\n?? ТЕСТ СЫРОГО СОЕДИНЕНИЯ");
            Console.WriteLine("=========================");

            try
            {
                // Создаем новое подключение
                Disconnect();
                if (!Connect(String.IsNullOrEmpty(SD.Server) ? "localhost" : SD.Server, int.IsPositive(SD.Port) ? SD.Port : NrecProtocolConstants.DEFAULT_PORT))
                {
                    return false;
                }

                Console.WriteLine("?? Отправляем просто байты: 0x01, 0x02, 0x03, 0x04");

                var rawData = new byte[] { 0x01, 0x02, 0x03, 0x04 };
                await _stream.WriteAsync(rawData, 0, rawData.Length);

                await Task.Delay(500);

                var isConnected = _tcpClient?.Connected == true;
                Console.WriteLine($"?? Состояние после отправки: {(isConnected ? "Активно" : "Разорвано")}");

                if (isConnected)
                {
                    Console.WriteLine("? Сервер не закрывает соединение на произвольные данные");

                    // Пробуем отправить еще данные
                    Console.WriteLine("?? Отправляем еще байты: 0x05, 0x06, 0x07, 0x08");
                    var moreData = new byte[] { 0x05, 0x06, 0x07, 0x08 };
                    await _stream.WriteAsync(moreData, 0, moreData.Length);

                    await Task.Delay(500);

                    isConnected = _tcpClient?.Connected == true;
                    Console.WriteLine($"?? Состояние после второй отправки: {(isConnected ? "Активно" : "Разорвано")}");

                    return isConnected;
                }
                else
                {
                    Console.WriteLine("? Сервер сразу закрывает соединение на любые данные");
                    return false;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"? Ошибка тестирования сырого соединения: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Тест различных типов COMMON запросов
        /// </summary>
        public async Task<bool> TestCommonTypesAsync()
        {
            if (_stream == null)
                return false;

            Console.WriteLine("?? ТЕСТ РАЗЛИЧНЫХ ТИПОВ COMMON ЗАПРОСОВ");
            Console.WriteLine("=======================================");

            // Тестируем разные значения типа для COMMON запроса
            var typesToTest = new byte[] { 0x00, 0x01, 0x02, 0x03, 0x04, 0x05, 0x10, 0x20, 0x40, 0x80, 0xFF };

            foreach (var typeValue in typesToTest)
            {
                Console.WriteLine($"?? Тестируем тип COMMON запроса: 0x{typeValue:X2}");

                try
                {
                    var success = await TestSingleCommonTypeAsync(typeValue);
                    if (success)
                    {
                        Console.WriteLine($"? НАЙДЕН РАБОЧИЙ ТИП: 0x{typeValue:X2}");
                        return true;
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"? Ошибка с типом 0x{typeValue:X2}: {ex.Message}");
                }

                await Task.Delay(100); // Пауза между тестами
            }

            Console.WriteLine("? НИ ОДИН ТИП COMMON ЗАПРОСА НЕ РАБОТАЕТ");
            return false;
        }

        /// <summary>
        /// Тестирует один тип COMMON запроса
        /// </summary>
        private async Task<bool> TestSingleCommonTypeAsync(byte typeValue)
        {
            try
            {
                // Создаем COMMON запрос с указанным типом
                var commonArg = new byte[13];
                var offset = 0;

                // DWORD id = -1 (все элементы)
                BitConverter.GetBytes((uint)0xFFFFFFFF).CopyTo(commonArg, offset);
                offset += 4;

                // DWORD upper = 0 (корневой уровень)
                BitConverter.GetBytes((uint)0).CopyTo(commonArg, offset);
                offset += 4;

                // DWORD link = 0 (нет связи)
                BitConverter.GetBytes((uint)0).CopyTo(commonArg, offset);
                offset += 4;

                // BYTE type = тестируемый тип
                commonArg[offset] = typeValue;

                var header = new NrecSockHeader
                {
                    Ident = 0x9271,  // NRECSOCK_COMMON_IDENTIFIER
                    Oper = (ushort)(1 | NrecProtocolConstants.LONG_OPER_FLAG), // NRECSOCK_COMMON_GETNAMED + флаг
                    Length = (uint)commonArg.Length,
                    HResult = 0,
                    Crc = CalculateModbusCrc(commonArg),
                    Sum = 0
                };

                header.Sum = CalculateHeaderSum(header);
                var headerBytes = StructureToBytes(header);

                // Отправляем
                await _stream.WriteAsync(headerBytes, 0, headerBytes.Length);
                await _stream.WriteAsync(commonArg, 0, commonArg.Length);

                // Читаем ответ с коротким таймаутом
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(3));
                var responseData = await ReadResponseCleanAsync(cts.Token);

                if (responseData != null && responseData.Length >= 4)
                {
                    var itemCount = BitConverter.ToUInt32(responseData, 0);
                    Console.WriteLine($"   ? Ответ получен: {itemCount} элементов");
                    return itemCount > 0;
                }

                return false;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Прямой ACCOUNT запрос
        /// </summary>
        public async Task<bool> TestDirectAccountRequestAsync()
        {
            if (_stream == null)
                return false;

            Console.WriteLine("?? НОВАЯ СТРАТЕГИЯ: Обход COMMON - сразу ACCOUNT запрос");
            Console.WriteLine("=====================================================");

            try
            {
                // Создаем простой ACCOUNT запрос данных для канала 1170
                var testDate = new DateTime(2024, 10, 25, 12, 0, 0);
                var paramDescr = new NrecAccountParamDescr
                {
                    Id = 1170, // Реальный канал из базы данных
                    DataType = NrecProtocolConstants.PARAM_TYPE_HALF,
                    DataSubtype = NrecProtocolConstants.PARAM_HALF_VALUE,
                    DateTime = new DateTimeRec(testDate),
                    Zone = 0,
                    NCuts = 1, // Минимум - один интервал
                    NDays = 1,
                    AppParam = 0
                };

                Console.WriteLine($"?? Тестируем прямой ACCOUNT запрос:");
                Console.WriteLine($"   Канал: {paramDescr.Id}");
                Console.WriteLine($"   Дата: {testDate:dd.MM.yyyy HH:mm}");
                Console.WriteLine($"   Интервалов: {paramDescr.NCuts}");

                // Подготавливаем данные запроса
                var paramData = StructureToBytes(paramDescr);
                var requestData = new byte[sizeof(uint) + paramData.Length];

                BitConverter.GetBytes((uint)1).CopyTo(requestData, 0);
                paramData.CopyTo(requestData, sizeof(uint));

                var header = new NrecSockHeader
                {
                    Ident = 0x9274,  // NRECSOCK_ACCOUNT_IDENTIFIER
                    Oper = (ushort)(NrecProtocolConstants.ACCOUNT_PARAM_GETBYDESCR | NrecProtocolConstants.LONG_OPER_FLAG),
                    Length = (uint)requestData.Length,
                    HResult = 0,
                    Crc = CalculateModbusCrc(requestData),
                    Sum = 0
                };

                header.Sum = CalculateHeaderSum(header);
                var headerBytes = StructureToBytes(header);

                Console.WriteLine($"?? ACCOUNT заголовок: {BitConverter.ToString(headerBytes.Take(8).ToArray())}...");
                Console.WriteLine($"?? Размер данных: {requestData.Length} байт");

                // Отправляем
                await _stream.WriteAsync(headerBytes, 0, headerBytes.Length);
                await _stream.WriteAsync(requestData, 0, requestData.Length);

                // Проверяем состояние соединения
                await Task.Delay(200);
                if (_tcpClient?.Connected != true)
                {
                    Console.WriteLine("? Сервер разорвал соединение на ACCOUNT запрос");
                    return false;
                }

                Console.WriteLine("? Соединение активно! Читаем ответ...");

                // Читаем ответ
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
                var responseData = await ReadResponseCleanAsync(cts.Token);

                if (responseData != null && responseData.Length >= 4)
                {
                    var itemCount = BitConverter.ToUInt32(responseData, 0);
                    Console.WriteLine($"?? ПРОРЫВ! ACCOUNT запрос сработал!");
                    Console.WriteLine($"?? Получен ответ: {itemCount} элементов, {responseData.Length} байт");

                    // Показываем первые байты ответа
                    Console.WriteLine($"?? Первые байты: {BitConverter.ToString(responseData.Take(32).ToArray())}...");
                    return true;
                }
                else
                {
                    Console.WriteLine("?? Пустой ответ, но соединение живо");
                    return false;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"? Ошибка прямого ACCOUNT запроса: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Упрощенное чтение ответа
        /// </summary>
        private async Task<byte[]?> ReadResponseCleanAsync(CancellationToken cancellationToken)
        {
            if (_stream == null)
                return null;

            try
            {
                // Ждем появления данных с таймаутом
                var maxWaitAttempts = 20;
                for (int i = 0; i < maxWaitAttempts; i++)
                {
                    if (_stream.DataAvailable)
                        break;

                    await Task.Delay(250, cancellationToken);

                    if (_tcpClient?.Connected != true)
                        return null;
                }

                if (!_stream.DataAvailable)
                    return null;

                // Читаем заголовок
                var headerBytes = new byte[Marshal.SizeOf<NrecSockHeader>()];
                await ReadExactSilentAsync(headerBytes, cancellationToken);

                var responseHeader = BytesToStructure<NrecSockHeader>(headerBytes);

                // Проверяем контрольную сумму заголовка
                if (!ValidateHeaderSum(responseHeader))
                    return null;

                // Обрабатываем ожидание
                if (responseHeader.HResult == NrecProtocolConstants.S_NREC_WAIT)
                {
                    await Task.Delay(500, cancellationToken);
                    return await ReadResponseCleanAsync(cancellationToken);
                }

                // Проверяем ошибки
                if (responseHeader.HResult != 0 && responseHeader.HResult != NrecProtocolConstants.S_NREC_UNDEF)
                    return null;

                // Читаем данные, если есть
                if (responseHeader.Length > 0)
                {
                    var responseData = new byte[responseHeader.Length];
                    await ReadExactSilentAsync(responseData, cancellationToken);

                    // Проверяем CRC данных
                    if (CalculateModbusCrc(responseData) != responseHeader.Crc)
                        return null;

                    return responseData;
                }

                return Array.Empty<byte>();
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Чтение точного количества байт
        /// </summary>
        private async Task ReadExactSilentAsync(byte[] buffer, CancellationToken cancellationToken)
        {
            if (_stream == null)
                throw new InvalidOperationException("Поток не инициализирован");

            int totalRead = 0;
            while (totalRead < buffer.Length)
            {
                int bytesRead = await _stream.ReadAsync(buffer, totalRead, buffer.Length - totalRead, cancellationToken);

                if (bytesRead == 0)
                    throw new InvalidOperationException("Соединение закрыто сервером");

                totalRead += bytesRead;
            }
        }

        /// <summary>
        /// Вычисляет CRC по алгоритму Modbus
        /// </summary>
        private ushort CalculateModbusCrc(byte[] data)
        {
            ushort crc = 0xFFFF;

            foreach (byte b in data)
            {
                crc ^= b;

                for (int i = 0; i < 8; i++)
                {
                    if ((crc & 0x0001) != 0)
                    {
                        crc = (ushort)((crc >> 1) ^ 0xA001);
                    }
                    else
                    {
                        crc >>= 1;
                    }
                }
            }

            return crc;
        }

        /// <summary>
        /// Вычисляет контрольную сумму заголовка
        /// </summary>
        private ushort CalculateHeaderSum(NrecSockHeader header)
        {
            var tempHeader = header;
            tempHeader.Sum = 0;

            var bytes = StructureToBytes(tempHeader);
            ushort sum = 0;

            for (int i = 0; i < 14; i += 2)
            {
                ushort word = BitConverter.ToUInt16(bytes, i);
                sum += word;
            }

            return sum;
        }

        /// <summary>
        /// Проверяет контрольную сумму заголовка
        /// </summary>
        private bool ValidateHeaderSum(NrecSockHeader header)
        {
            var calculatedSum = CalculateHeaderSum(header);
            return calculatedSum == header.Sum;
        }

        /// <summary>
        /// Преобразует структуру в массив байтов
        /// </summary>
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
                handle.Free();
            }

            return bytes;
        }

        /// <summary>
        /// Преобразует массив байтов в структуру
        /// </summary>
        private T BytesToStructure<T>(byte[] bytes) where T : struct
        {
            var handle = GCHandle.Alloc(bytes, GCHandleType.Pinned);

            try
            {
                return Marshal.PtrToStructure<T>(handle.AddrOfPinnedObject());
            }
            finally
            {
                handle.Free();
            }
        }

        public void Dispose()
        {
            if (!_disposed)
            {
                Disconnect();
                _disposed = true;
            }
        }

        /// <summary>
        /// Тестирует операцию ACCOUNT GETINFO (0x0001)
        /// </summary>
        public async Task<bool> TestAccountGetInfoAsync()
        {
            if (_stream == null)
                return false;

            Console.WriteLine("?? ТЕСТИРОВАНИЕ ACCOUNT GETINFO (0x0001)");
            Console.WriteLine("=========================================");

            try
            {
                // Создаем новое подключение
                Disconnect();
                if (!Connect(String.IsNullOrEmpty(SD.Server) ? "localhost" : SD.Server, int.IsPositive(SD.Port) ? SD.Port : NrecProtocolConstants.DEFAULT_PORT))
                {
                    return false;
                }

                // Создаем заголовок для операции GETINFO без данных
                var header = new NrecSockHeader
                {
                    Ident = NrecProtocolConstants.ACCOUNT_IDENTIFIER, // 0x9274
                    Oper = 0x0001, // NRECSOCK_ACCOUNT_GETINFO
                    Length = 0,     // Без данных
                    HResult = 0,
                    Crc = 0,        // Нет данных - нет CRC
                    Sum = 0
                };

                header.Sum = CalculateHeaderSum(header);
                var headerBytes = StructureToBytes(header);

                Console.WriteLine($"?? Отправляем GETINFO запрос:");
                Console.WriteLine($"   • Ident: 0x{header.Ident:X4}");
                Console.WriteLine($"   • Oper: 0x{header.Oper:X4}");
                Console.WriteLine($"   • Length: {header.Length}");
                Console.WriteLine($"   • Заголовок: {BitConverter.ToString(headerBytes)}");

                // Отправляем заголовок
                await _stream.WriteAsync(headerBytes, 0, headerBytes.Length);

                // Проверяем, есть ли ответ
                await Task.Delay(1000);

                if (_stream.DataAvailable)
                {
                    Console.WriteLine("? Сервер прислал ответ!");

                    // Читаем ответ
                    var responseHeader = new byte[16];
                    await _stream.ReadAsync(responseHeader, 0, 16);
                    Console.WriteLine($"?? Ответ заголовок: {BitConverter.ToString(responseHeader)}");

                    // Парсим заголовок ответа
                    var parsedHeader = BytesToStructure<NrecSockHeader>(responseHeader);
                    Console.WriteLine($"?? Разобранный ответ:");
                    Console.WriteLine($"   • Ident: 0x{parsedHeader.Ident:X4}");
                    Console.WriteLine($"   • Oper: 0x{parsedHeader.Oper:X4}");
                    Console.WriteLine($"   • Length: {parsedHeader.Length}");
                    Console.WriteLine($"   • HResult: 0x{parsedHeader.HResult:X8}");

                    // Если есть данные в ответе, читаем их
                    if (parsedHeader.Length > 0)
                    {
                        Console.WriteLine($"?? Читаем данные ответа ({parsedHeader.Length} байт)...");
                        var responseData = new byte[parsedHeader.Length];
                        await _stream.ReadAsync(responseData, 0, responseData.Length);
                        Console.WriteLine($"?? Данные: {BitConverter.ToString(responseData)}");

                        // Анализируем данные
                        await AnalyzeGetInfoResponseAsync(responseData);
                    }

                    return true;
                }
                else
                {
                    Console.WriteLine("?? Ответ не получен, но соединение живо");
                    return _tcpClient?.Connected == true;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"? Ошибка операции GETINFO: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Анализирует ответ операции GETINFO
        /// </summary>
        private async Task AnalyzeGetInfoResponseAsync(byte[] data)
        {
            Console.WriteLine($"\n?? АНАЛИЗ ДАННЫХ GETINFO:");
            Console.WriteLine($"=============================");

            if (data.Length == 0)
            {
                Console.WriteLine("?? Данные отсутствуют");
                return;
            }

            Console.WriteLine($"?? Размер данных: {data.Length} байт");
            Console.WriteLine($"?? Hex дамп: {BitConverter.ToString(data)}");

            // Пробуем интерпретировать как различные структуры
            if (data.Length >= 4)
            {
                var uint32Value = BitConverter.ToUInt32(data, 0);
                Console.WriteLine($"?? Как UINT32: {uint32Value}");

                if (data.Length >= 8)
                {
                    var uint64Value = BitConverter.ToUInt64(data, 0);
                    Console.WriteLine($"?? Как UINT64: {uint64Value}");

                    if (data.Length >= 16)
                    {
                        // Возможно это структура с несколькими полями
                        Console.WriteLine($"??? Возможная структура:");
                        for (int i = 0; i < Math.Min(data.Length / 4, 8); i++)
                        {
                            var value = BitConverter.ToUInt32(data, i * 4);
                            Console.WriteLine($"   Поле {i}: 0x{value:X8} ({value})");
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Тестирует все известные ACCOUNT операции
        /// </summary>
        public async Task TestAllAccountOperationsAsync()
        {
            Console.WriteLine("?? ТЕСТИРОВАНИЕ ВСЕХ ACCOUNT ОПЕРАЦИИ");
            Console.WriteLine("=====================================");

            // Известные операции из констант
            var knownOperations = new (ushort op, string name)[]
            {
                (0x0001, "GETINFO"),
                (0x0002, "GETCUTS"),
                (0x0003, "GETDEVCUTS"),
                (0x0004, "PARAM_GETBYID"),
                (0x0005, "PARAM_GETBYDESCR"),
                (0x0006, "PARAM_GETZONES")
            };

            var successfulOps = new List<(ushort op, string name)>();

            foreach (var (op, name) in knownOperations)
            {
                Console.WriteLine($"\n?? Тестируем операцию 0x{op:X4} ({name}):");

                try
                {
                    var success = await TestSingleAccountOperationAsync(op, name);
                    if (success)
                    {
                        Console.WriteLine($"? Операция {name} работает!");
                        successfulOps.Add((op, name));
                    }
                    else
                    {
                        Console.WriteLine($"? Операция {name} не работает");
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"? Ошибка при тестировании {name}: {ex.Message}");
                }

                await Task.Delay(200); // Пауза между тестами
            }

            Console.WriteLine($"\n?? РЕЗУЛЬТАТЫ ТЕСТИРОВАНИЯ:");
            Console.WriteLine($"============================");
            Console.WriteLine($"Успешных операций: {successfulOps.Count}/{knownOperations.Length}");

            if (successfulOps.Count > 0)
            {
                Console.WriteLine("? Рабочие операции:");
                foreach (var (op, name) in successfulOps)
                {
                    Console.WriteLine($"   • 0x{op:X4} - {name}");
                }
            }
        }

        /// <summary>
        /// Тестирует одну ACCOUNT операцию
        /// </summary>
        private async Task<bool> TestSingleAccountOperationAsync(ushort operation, string operationName)
        {
            try
            {
                // Создаем новое подключение для каждого теста
                Disconnect();
                if (!Connect(String.IsNullOrEmpty(SD.Server) ? "localhost" : SD.Server, int.IsPositive(SD.Port) ? SD.Port : NrecProtocolConstants.DEFAULT_PORT))
                {
                    return false;
                }

                var header = new NrecSockHeader
                {
                    Ident = NrecProtocolConstants.ACCOUNT_IDENTIFIER,
                    Oper = operation,
                    Length = 0,
                    HResult = 0,
                    Crc = 0,
                    Sum = 0
                };

                header.Sum = CalculateHeaderSum(header);
                var headerBytes = StructureToBytes(header);

                // Отправляем
                await _stream.WriteAsync(headerBytes, 0, headerBytes.Length);

                // Ждем ответ
                await Task.Delay(500);

                if (_stream.DataAvailable)
                {
                    var responseHeader = new byte[16];
                    var bytesRead = await _stream.ReadAsync(responseHeader, 0, 16);

                    if (bytesRead == 16)
                    {
                        var parsedHeader = BytesToStructure<NrecSockHeader>(responseHeader);
                        Console.WriteLine($"   Ответ: Oper=0x{parsedHeader.Oper:X4}, HResult=0x{parsedHeader.HResult:X8}, Length={parsedHeader.Length}");

                        // Если есть данные, читаем их
                        if (parsedHeader.Length > 0)
                        {
                            var responseData = new byte[parsedHeader.Length];
                            await _stream.ReadAsync(responseData, 0, responseData.Length);
                            Console.WriteLine($"   Данные ({parsedHeader.Length} байт): {BitConverter.ToString(responseData.Take(32).ToArray())}...");
                        }

                        return true;
                    }
                }
                else
                {
                    Console.WriteLine($"   Нет ответа, но соединение: {_tcpClient?.Connected}");
                }

                return false;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"   Ошибка: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Тестирует получение реальных данных энергопотребления
        /// </summary>
        public async Task TestDataRetrievalAsync()
        {
            Console.WriteLine("?? ТЕСТИРОВАНИЕ ПОЛУЧЕНИЯ РЕАЛЬНЫХ ДАННЫХ");
            Console.WriteLine("==========================================");

            // Попробуем операцию PARAM_GETBYID (0x0004) с реальными параметрами
            await TestParamGetByIdAsync();

            // Попробуем операцию PARAM_GETBYDESCR (0x0005) с реальными параметрами  
            await TestParamGetByDescrAsync();
        }

        /// <summary>
        /// Тестирует операцию PARAM_GETBYID
        /// </summary>
        private async Task TestParamGetByIdAsync()
        {
            Console.WriteLine("\n?? ТЕСТ: PARAM_GETBYID (0x0004)");
            Console.WriteLine("=================================");

            try
            {
                Disconnect();
                if (!Connect(String.IsNullOrEmpty(SD.Server) ? "localhost" : SD.Server, int.IsPositive(SD.Port) ? SD.Port : NrecProtocolConstants.DEFAULT_PORT))
                {
                    return;
                }

                // Создаем структуру для запроса данных по ID
                var requestData = new byte[32]; // Примерный размер
                var offset = 0;

                // Тип данных - получасовые
                requestData[offset++] = NrecProtocolConstants.PARAM_TYPE_HALF;

                // Подтип - значение
                requestData[offset++] = NrecProtocolConstants.PARAM_HALF_VALUE;

                // Дата и время (текущая дата)
                var now = DateTime.Now;
                var dateTime = new DateTimeRec(now);
                var dateTimeBytes = StructureToBytes(dateTime);
                dateTimeBytes.CopyTo(requestData, offset);
                offset += dateTimeBytes.Length;

                // Zone = 0
                BitConverter.GetBytes((uint)0).CopyTo(requestData, offset);
                offset += 4;

                // NCuts = 1
                BitConverter.GetBytes((int)1).CopyTo(requestData, offset);
                offset += 4;

                // NDays = 1
                BitConverter.GetBytes((int)1).CopyTo(requestData, offset);
                offset += 4;

                // NIds = 1
                BitConverter.GetBytes((int)1).CopyTo(requestData, offset);
                offset += 4;

                // ID канала = 1170
                BitConverter.GetBytes((uint)1170).CopyTo(requestData, offset);
                offset += 4;

                // Обрезаем массив до реального размера
                var actualRequestData = new byte[offset];
                Array.Copy(requestData, actualRequestData, offset);

                var header = new NrecSockHeader
                {
                    Ident = NrecProtocolConstants.ACCOUNT_IDENTIFIER,
                    Oper = 0x0004, // PARAM_GETBYID
                    Length = (uint)actualRequestData.Length,
                    HResult = 0,
                    Crc = CalculateModbusCrc(actualRequestData),
                    Sum = 0
                };

                header.Sum = CalculateHeaderSum(header);
                var headerBytes = StructureToBytes(header);

                Console.WriteLine($"?? Отправляем PARAM_GETBYID:");
                Console.WriteLine($"   Размер данных: {actualRequestData.Length} байт");
                Console.WriteLine($"   Данные: {BitConverter.ToString(actualRequestData)}");

                // Отправляем
                await _stream.WriteAsync(headerBytes, 0, headerBytes.Length);
                await _stream.WriteAsync(actualRequestData, 0, actualRequestData.Length);

                // Читаем ответ
                await Task.Delay(1000);

                if (_stream.DataAvailable)
                {
                    var responseHeader = new byte[16];
                    await _stream.ReadAsync(responseHeader, 0, 16);
                    var parsedHeader = BytesToStructure<NrecSockHeader>(responseHeader);

                    Console.WriteLine($"? Получен ответ PARAM_GETBYID:");
                    Console.WriteLine($"   HResult: 0x{parsedHeader.HResult:X8}");
                    Console.WriteLine($"   Length: {parsedHeader.Length}");

                    if (parsedHeader.Length > 0)
                    {
                        var responseData = new byte[parsedHeader.Length];
                        await _stream.ReadAsync(responseData, 0, responseData.Length);
                        Console.WriteLine($"   Данные: {BitConverter.ToString(responseData)}");

                        // Пробуем распарсить как данные энергопотребления
                        await ParseEnergyDataAsync(responseData);
                    }
                }
                else
                {
                    Console.WriteLine("?? Нет ответа на PARAM_GETBYID");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"? Ошибка PARAM_GETBYID: {ex.Message}");
            }
        }

        /// <summary>
        /// Тестирует операцию PARAM_GETBYDESCR
        /// </summary>
        private async Task TestParamGetByDescrAsync()
        {
            Console.WriteLine("\n?? ТЕСТ: PARAM_GETBYDESCR (0x0005)");
            Console.WriteLine("===================================");

            try
            {
                Disconnect();
                if (!Connect(String.IsNullOrEmpty(SD.Server) ? "localhost" : SD.Server, int.IsPositive(SD.Port) ? SD.Port : NrecProtocolConstants.DEFAULT_PORT))
                {
                    return;
                }

                // Создаем минимальный запрос с одним параметром
                var paramDescr = new NrecAccountParamDescr
                {
                    Id = 1170, // Известный канал
                    DataType = NrecProtocolConstants.PARAM_TYPE_HALF,
                    DataSubtype = NrecProtocolConstants.PARAM_HALF_VALUE,
                    DateTime = new DateTimeRec(DateTime.Now),
                    Zone = 0,
                    NCuts = 1,
                    NDays = 1,
                    AppParam = 0
                };

                var paramData = StructureToBytes(paramDescr);
                var requestData = new byte[sizeof(uint) + paramData.Length];

                // Количество параметров = 1
                BitConverter.GetBytes((uint)1).CopyTo(requestData, 0);
                // Данные параметра
                paramData.CopyTo(requestData, sizeof(uint));

                var header = new NrecSockHeader
                {
                    Ident = NrecProtocolConstants.ACCOUNT_IDENTIFIER,
                    Oper = 0x0005, // PARAM_GETBYDESCR
                    Length = (uint)requestData.Length,
                    HResult = 0,
                    Crc = CalculateModbusCrc(requestData),
                    Sum = 0
                };

                header.Sum = CalculateHeaderSum(header);
                var headerBytes = StructureToBytes(header);

                Console.WriteLine($"?? Отправляем PARAM_GETBYDESCR:");
                Console.WriteLine($"   Канал: {paramDescr.Id}");
                Console.WriteLine($"   Дата: {paramDescr.DateTime.ToDateTime():dd.MM.yyyy HH:mm}");
                Console.WriteLine($"   Размер данных: {requestData.Length} байт");

                // Отправляем
                await _stream.WriteAsync(headerBytes, 0, headerBytes.Length);
                await _stream.WriteAsync(requestData, 0, requestData.Length);

                // Читаем ответ
                await Task.Delay(1000);

                if (_stream.DataAvailable)
                {
                    var responseHeader = new byte[16];
                    await _stream.ReadAsync(responseHeader, 0, 16);
                    var parsedHeader = BytesToStructure<NrecSockHeader>(responseHeader);

                    Console.WriteLine($"? Получен ответ PARAM_GETBYDESCR:");
                    Console.WriteLine($"   HResult: 0x{parsedHeader.HResult:X8}");
                    Console.WriteLine($"   Length: {parsedHeader.Length}");

                    if (parsedHeader.Length > 0)
                    {
                        var responseData = new byte[parsedHeader.Length];
                        await _stream.ReadAsync(responseData, 0, responseData.Length);
                        Console.WriteLine($"   Данные: {BitConverter.ToString(responseData.Take(64).ToArray())}...");

                        // Пробуем распарсить как данные энергопотребления
                        await ParseEnergyDataAsync(responseData);
                    }
                }
                else
                {
                    Console.WriteLine("?? Нет ответа на PARAM_GETBYDESCR");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"? Ошибка PARAM_GETBYDESCR: {ex.Message}");
            }
        }

        /// <summary>
        /// Парсит данные энергопотребления
        /// </summary>
        private async Task ParseEnergyDataAsync(byte[] data)
        {
            Console.WriteLine($"\n?? ПАРСИНГ ДАННЫХ ЭНЕРГОПОТРЕБЛЕНИЯ:");
            Console.WriteLine($"====================================");

            if (data.Length < 4)
            {
                Console.WriteLine("?? Данные слишком малы для парсинга");
                return;
            }

            try
            {
                // Читаем количество элементов
                var itemCount = BitConverter.ToUInt32(data, 0);
                Console.WriteLine($"?? Количество элементов: {itemCount}");

                if (itemCount == 0)
                {
                    Console.WriteLine("?? Нет элементов данных");
                    return;
                }

                var offset = sizeof(uint);
                var itemSize = Marshal.SizeOf<NrecAccountParamData>();

                Console.WriteLine($"?? Размер элемента: {itemSize} байт");
                Console.WriteLine($"?? Ожидаемый размер данных: {sizeof(uint) + itemSize * itemCount} байт");
                Console.WriteLine($"?? Фактический размер данных: {data.Length} байт");

                for (int i = 0; i < itemCount && offset + itemSize <= data.Length; i++)
                {
                    var itemBytes = new byte[itemSize];
                    Array.Copy(data, offset, itemBytes, 0, itemSize);

                    var paramData = BytesToStructure<NrecAccountParamData>(itemBytes);

                    Console.WriteLine($"?? Элемент {i + 1}:");
                    Console.WriteLine($"   ID: {paramData.Id}");
                    Console.WriteLine($"   Время: {paramData.DateTime.ToDateTime():dd.MM.yyyy HH:mm:ss}");
                    Console.WriteLine($"   Значение: {paramData.Value:F3}");
                    Console.WriteLine($"   Статус: 0x{paramData.Status:X2} ({paramData.GetStatusDescription()})");

                    offset += itemSize;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"? Ошибка парсинга: {ex.Message}");
                Console.WriteLine($"?? Hex дамп данных: {BitConverter.ToString(data)}");
            }
        }

        /// <summary>
        /// Получает исторические данные энергопотребления за указанный период
        /// </summary>
        public async Task<EnergyDataResponse> GetEnergyDataHistoricalAsync(uint channelId, DateTime startDate, DateTime endDate)
        {
            if (_stream == null)
                return new EnergyDataResponse { Success = false, ErrorMessage = "Нет подключения к серверу" };

            try
            {
                // Создаем новое подключение для каждого запроса
                Disconnect();
                if (!Connect(String.IsNullOrEmpty(SD.Server) ? "localhost" : SD.Server, int.IsPositive(SD.Port) ? SD.Port : NrecProtocolConstants.DEFAULT_PORT))
                {
                    return new EnergyDataResponse { Success = false, ErrorMessage = "Не удалось подключиться к серверу" };
                }

                // Вычисляем количество получасовых интервалов
                var totalMinutes = (endDate - startDate).TotalMinutes;
                var halfHourIntervals = Math.Max(1, (int)Math.Ceiling(totalMinutes / 30.0));

                // Создаем запрос на получение данных
                var paramDescr = new NrecAccountParamDescr
                {
                    Id = channelId,
                    DataType = NrecProtocolConstants.PARAM_TYPE_HALF,
                    DataSubtype = NrecProtocolConstants.PARAM_HALF_VALUE,
                    DateTime = new DateTimeRec(startDate),
                    Zone = 0,
                    NCuts = (ushort)halfHourIntervals,
                    NDays = (ushort)Math.Max(1, (int)Math.Ceiling((endDate - startDate).TotalDays)),
                    AppParam = 0
                };

                var paramData = StructureToBytes(paramDescr);
                var requestData = new byte[sizeof(uint) + paramData.Length];

                // Количество параметров = 1
                BitConverter.GetBytes((uint)1).CopyTo(requestData, 0);
                // Данные параметра
                paramData.CopyTo(requestData, sizeof(uint));

                var header = new NrecSockHeader
                {
                    Ident = NrecProtocolConstants.ACCOUNT_IDENTIFIER,
                    Oper = 0x0005, // PARAM_GETBYDESCR
                    Length = (uint)requestData.Length,
                    HResult = 0,
                    Crc = CalculateModbusCrc(requestData),
                    Sum = 0
                };

                header.Sum = CalculateHeaderSum(header);
                var headerBytes = StructureToBytes(header);

                // Отправляем запрос
                await _stream.WriteAsync(headerBytes, 0, headerBytes.Length);
                await _stream.WriteAsync(requestData, 0, requestData.Length);

                // Читаем ответ с увеличенным таймаутом
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
                var responseData = await ReadResponseWithRetryAsync(cts.Token);

                if (responseData != null && responseData.Length >= 4)
                {
                    return ParseEnergyDataResponse(responseData, startDate, endDate);
                }
                else
                {
                    return new EnergyDataResponse { Success = false, ErrorMessage = "Пустой ответ от сервера" };
                }
            }
            catch (Exception ex)
            {
                return new EnergyDataResponse { Success = false, ErrorMessage = $"Ошибка запроса данных: {ex.Message}" };
            }
        }

        /// <summary>
        /// Получает информацию о зонах системы
        /// </summary>
        public async Task<SystemZonesResponse> GetSystemZonesAsync()
        {
            if (_stream == null)
                return new SystemZonesResponse { Success = false, ErrorMessage = "Нет подключения к серверу" };

            try
            {
                // Создаем новое подключение
                Disconnect();
                if (!Connect(String.IsNullOrEmpty(SD.Server) ? "localhost" : SD.Server, int.IsPositive(SD.Port) ? SD.Port : NrecProtocolConstants.DEFAULT_PORT))
                {
                    return new SystemZonesResponse { Success = false, ErrorMessage = "Не удалось подключиться к серверу" };
                }

                var header = new NrecSockHeader
                {
                    Ident = NrecProtocolConstants.ACCOUNT_IDENTIFIER,
                    Oper = 0x0006, // PARAM_GETZONES
                    Length = 0,
                    HResult = 0,
                    Crc = 0,
                    Sum = 0
                };

                header.Sum = CalculateHeaderSum(header);
                var headerBytes = StructureToBytes(header);

                // Отправляем запрос
                await _stream.WriteAsync(headerBytes, 0, headerBytes.Length);

                // Читаем ответ
                await Task.Delay(1000);

                if (_stream.DataAvailable)
                {
                    var responseHeader = new byte[16];
                    await _stream.ReadAsync(responseHeader, 0, 16);
                    var parsedHeader = BytesToStructure<NrecSockHeader>(responseHeader);

                    if (parsedHeader.Length > 0)
                    {
                        var responseData = new byte[parsedHeader.Length];
                        await _stream.ReadAsync(responseData, 0, responseData.Length);

                        return new SystemZonesResponse
                        {
                            Success = true,
                            RawData = responseData,
                            ErrorMessage = null
                        };
                    }
                }

                return new SystemZonesResponse { Success = false, ErrorMessage = "Нет данных о зонах" };
            }
            catch (Exception ex)
            {
                return new SystemZonesResponse { Success = false, ErrorMessage = $"Ошибка запроса зон: {ex.Message}" };
            }
        }

        /// <summary>
        /// Чтение ответа с повторными попытками
        /// </summary>
        private async Task<byte[]?> ReadResponseWithRetryAsync(CancellationToken cancellationToken)
        {
            const int maxRetries = 3;

            for (int attempt = 1; attempt <= maxRetries; attempt++)
            {
                try
                {
                    var result = await ReadResponseCleanAsync(cancellationToken);
                    if (result != null && result.Length > 0)
                        return result;
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Ошибка чтения ответа (попытка {attempt}): {ex.Message}");
                }

                await Task.Delay(1000, cancellationToken);
            }

            return null;
        }

        /// <summary>
        /// Получает получасовые данные (HALF файлы)
        /// </summary>
        /// <param name="channelId">ID канала</param>
        /// <param name="startDate">Начальная дата</param>
        /// <param name="endDate">Конечная дата</param>
        /// <param name="valueType">Тип значения: VALUE, MIN, MAX, AVER, SUM</param>
        /// <returns>Ответ с получасовыми данными</returns>
        public async Task<EnergyDataResponse> GetHalfHourDataAsync(
            uint channelId,
            DateTime startDate,
            DateTime endDate,
            byte valueType = NrecProtocolConstants.PARAM_HALF_VALUE)
        {
            return await GetEnergyDataByTypeAsync(channelId, startDate, endDate,
                NrecProtocolConstants.PARAM_TYPE_HALF, valueType);
        }

        /// <summary>
        /// Получает суточные данные (DAY файлы)
        /// </summary>
        /// <param name="channelId">ID канала</param>
        /// <param name="startDate">Начальная дата</param>
        /// <param name="endDate">Конечная дата</param>
        /// <param name="valueType">Тип значения: VALUE, MIN, MAX, AVER, SUM</param>
        /// <returns>Ответ с суточными данными</returns>
        public async Task<EnergyDataResponse> GetDailyDataAsync(
            uint channelId,
            DateTime startDate,
            DateTime endDate,
            byte valueType = NrecProtocolConstants.PARAM_DAY_VALUE)
        {
            return await GetEnergyDataByTypeAsync(channelId, startDate, endDate,
                NrecProtocolConstants.PARAM_TYPE_DAY, valueType);
        }

        /// <summary>
        /// Получает минутные данные
        /// </summary>
        /// <param name="channelId">ID канала</param>
        /// <param name="startDate">Начальная дата</param>
        /// <param name="endDate">Конечная дата</param>
        /// <param name="valueType">Тип значения: VALUE, MIN, MAX, AVER, SUM</param>
        /// <returns>Ответ с минутными данными</returns>
        public async Task<EnergyDataResponse> GetMinuteDataAsync(
            uint channelId,
            DateTime startDate,
            DateTime endDate,
            byte valueType = NrecProtocolConstants.PARAM_MIN_VALUE)
        {
            return await GetEnergyDataByTypeAsync(channelId, startDate, endDate,
                NrecProtocolConstants.PARAM_TYPE_MIN, valueType);
        }

        /// <summary>
        /// Получает месячные данные
        /// </summary>
        /// <param name="channelId">ID канала</param>
        /// <param name="startDate">Начальная дата</param>
        /// <param name="endDate">Конечная дата</param>
        /// <param name="valueType">Тип значения (обычно 1)</param>
        /// <returns>Ответ с месячными данными</returns>
        public async Task<EnergyDataResponse> GetMonthlyDataAsync(
            uint channelId,
            DateTime startDate,
            DateTime endDate,
            byte valueType = 1)
        {
            return await GetEnergyDataByTypeAsync(channelId, startDate, endDate,
                NrecProtocolConstants.PARAM_TYPE_MONTH, valueType);
        }

        /// <summary>
        /// Получает данные энергопотребления с указанием типа (получасовые, суточные и т.д.)
        /// </summary>
        /// <param name="channelId">ID канала</param>
        /// <param name="startDate">Начальная дата</param>
        /// <param name="endDate">Конечная дата</param>
        /// <param name="dataType">Тип данных (HALF=3, DAY=4, MIN=2)</param>
        /// <param name="dataSubtype">Подтип данных (VALUE=1, MIN=2, MAX=3, AVER=4, SUM=5)</param>
        /// <returns>Ответ с данными энергопотребления</returns>
        public async Task<EnergyDataResponse> GetEnergyDataByTypeAsync(
            uint channelId,
            DateTime startDate,
            DateTime endDate,
            byte dataType = NrecProtocolConstants.PARAM_TYPE_HALF,
            byte dataSubtype = NrecProtocolConstants.PARAM_HALF_VALUE)
        {
            if (_stream == null)
                return new EnergyDataResponse { Success = false, ErrorMessage = "Нет подключения к серверу" };

            try
            {
                // Создаем новое подключение для каждого запроса
                Disconnect();
                if (!Connect(String.IsNullOrEmpty(SD.Server) ? "localhost" : SD.Server, int.IsPositive(SD.Port) ? SD.Port : NrecProtocolConstants.DEFAULT_PORT))
                {
                    return new EnergyDataResponse { Success = false, ErrorMessage = "Не удалось подключиться к серверу" };
                }

                // Вычисляем количество интервалов в зависимости от типа данных
                var intervals = CalculateIntervalsByDataType(startDate, endDate, dataType);

                // Создаем запрос на получение данных
                var paramDescr = new NrecAccountParamDescr
                {
                    Id = channelId,
                    DataType = dataType,           // ТИП ДАННЫХ: получасовые (HALF), суточные (DAY) и т.д.
                    DataSubtype = dataSubtype,     // ПОДТИП: значение, минимум, максимум и т.д.
                    DateTime = new DateTimeRec(startDate),
                    Zone = 0,
                    NCuts = (ushort)intervals,
                    NDays = (ushort)Math.Max(1, (int)Math.Ceiling((endDate - startDate).TotalDays)),
                    AppParam = 0
                };

                var paramData = StructureToBytes(paramDescr);
                var requestData = new byte[sizeof(uint) + paramData.Length];

                // Количество параметров = 1
                BitConverter.GetBytes((uint)1).CopyTo(requestData, 0);
                // Данные параметра
                paramData.CopyTo(requestData, sizeof(uint));

                var header = new NrecSockHeader
                {
                    Ident = NrecProtocolConstants.ACCOUNT_IDENTIFIER,
                    Oper = 0x0005, // PARAM_GETBYDESCR
                    Length = (uint)requestData.Length,
                    HResult = 0,
                    Crc = CalculateModbusCrc(requestData),
                    Sum = 0
                };

                header.Sum = CalculateHeaderSum(header);
                var headerBytes = StructureToBytes(header);

                // Отправляем запрос
                await _stream.WriteAsync(headerBytes, 0, headerBytes.Length);
                await _stream.WriteAsync(requestData, 0, requestData.Length);

                // Читаем ответ с увеличенным таймаутом
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
                var responseData = await ReadResponseWithRetryAsync(cts.Token);

                if (responseData != null && responseData.Length >= 4)
                {
                    return ParseEnergyDataResponse(responseData, startDate, endDate);
                }
                else
                {
                    return new EnergyDataResponse { Success = false, ErrorMessage = "Пустой ответ от сервера" };
                }
            }
            catch (Exception ex)
            {
                return new EnergyDataResponse { Success = false, ErrorMessage = $"Ошибка запроса данных: {ex.Message}" };
            }
        }

        /// <summary>
        /// Вычисляет количество интервалов в зависимости от типа данных
        /// </summary>
        /// <param name="start">Начальная дата</param>
        /// <param name="end">Конечная дата</param>
        /// <param name="dataType">Тип данных</param>
        /// <returns>Количество интервалов</returns>
        private int CalculateIntervalsByDataType(DateTime start, DateTime end, byte dataType)
        {
            var totalTime = end - start;

            return dataType switch
            {
                NrecProtocolConstants.PARAM_TYPE_MIN => (int)Math.Ceiling(totalTime.TotalMinutes),
                NrecProtocolConstants.PARAM_TYPE_HALF => (int)Math.Ceiling(totalTime.TotalMinutes / 30.0),
                NrecProtocolConstants.PARAM_TYPE_DAY => (int)Math.Ceiling(totalTime.TotalDays),
                NrecProtocolConstants.PARAM_TYPE_MONTH => (int)Math.Ceiling(totalTime.TotalDays / 30.0),
                _ => (int)Math.Ceiling(totalTime.TotalMinutes / 30.0) // По умолчанию получасовые
            };
        }

        /// <summary>
        /// Парсит ответ с данными энергопотребления
        /// </summary>
        /// <param name="data">Данные ответа</param>
        /// <param name="startDate">Начальная дата</param>
        /// <param name="endDate">Конечная дата</param>
        /// <returns>Распарсенный ответ</returns>
        private EnergyDataResponse ParseEnergyDataResponse(byte[] data, DateTime startDate, DateTime endDate)
        {
            try
            {
                var response = new EnergyDataResponse { Success = true, DataPoints = new List<EnergyDataPoint>() };

                if (data.Length < 4)
                {
                    return new EnergyDataResponse { Success = false, ErrorMessage = "Недостаточно данных для анализа" };
                }

                // Читаем количество элементов
                var itemCount = BitConverter.ToUInt32(data, 0);

                if (itemCount == 0)
                {
                    return new EnergyDataResponse { Success = true, DataPoints = new List<EnergyDataPoint>() };
                }

                var offset = sizeof(uint);
                var itemSize = Marshal.SizeOf<NrecAccountParamData>();

                for (int i = 0; i < itemCount && offset + itemSize <= data.Length; i++)
                {
                    var itemBytes = new byte[itemSize];
                    Array.Copy(data, offset, itemBytes, 0, itemSize);

                    var paramData = BytesToStructure<NrecAccountParamData>(itemBytes);

                    response.DataPoints.Add(new EnergyDataPoint
                    {
                        DateTime = paramData.DateTime.ToDateTime(),
                        Value = paramData.Value,
                        Status = paramData.Status,
                        ChannelId = paramData.Id,
                        IsValid = paramData.Status == 0, // Статус 0 = OK
                        StatusDescription = GetStatusDescription(paramData.Status)
                    });

                    offset += itemSize;
                }

                return response;
            }
            catch (Exception ex)
            {
                return new EnergyDataResponse { Success = false, ErrorMessage = $"Ошибка парсинга данных: {ex.Message}" };
            }
        }

        /// <summary>
        /// Получает описание статуса данных
        /// </summary>
        /// <param name="status">Статус данных</param>
        /// <returns>Описание статуса</returns>
        private string GetStatusDescription(byte status)
        {
            return status switch
            {
                0 => "OK",
                1 => "Неверный тип",
                2 => "Неверный подтип",
                3 => "Неверный элемент",
                4 => "Нет данных",
                5 => "Неверные данные",
                _ => $"Неизвестный статус ({status})"
            };
        }

        /// <summary>
        /// Получает описание типа данных
        /// </summary>
        /// <param name="dataType">Тип данных</param>
        /// <returns>Описание типа</returns>
        public static string GetDataTypeDescription(byte dataType)
        {
            return dataType switch
            {
                NrecProtocolConstants.PARAM_TYPE_CURRENT => "Текущие данные",
                NrecProtocolConstants.PARAM_TYPE_MIN => "Минутные данные",
                NrecProtocolConstants.PARAM_TYPE_HALF => "Получасовые данные (HALF файлы)",
                NrecProtocolConstants.PARAM_TYPE_DAY => "Суточные данные (DAY файлы)",
                NrecProtocolConstants.PARAM_TYPE_REG => "Регистры",
                NrecProtocolConstants.PARAM_TYPE_MONTH => "Месячные данные",
                _ => $"Неизвестный тип ({dataType})"
            };
        }

        /// <summary>
        /// Получает описание подтипа данных
        /// </summary>
        /// <param name="dataSubtype">Подтип данных</param>
        /// <returns>Описание подтипа</returns>
        public static string GetDataSubtypeDescription(byte dataSubtype)
        {
            return dataSubtype switch
            {
                1 => "Значение",
                2 => "Минимум",
                3 => "Максимум",
                4 => "Среднее",
                5 => "Сумма",
                _ => $"Неизвестный подтип ({dataSubtype})"
            };
        }
    }
}