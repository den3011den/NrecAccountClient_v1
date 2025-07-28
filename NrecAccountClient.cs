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