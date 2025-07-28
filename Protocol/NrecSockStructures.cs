using System.Runtime.InteropServices;

namespace NrecAccountClient.Protocol
{
    /// <summary>
    /// Базовые константы протокола
    /// </summary>
    public static class NrecProtocolConstants
    {
        // Флаги операций
        public const ushort ANSWER_FLAG = 0x8000;
        public const ushort CALLING_FLAG = 0x4000;
        public const ushort LONG_OPER_FLAG = 0x2000;

        // Стандартные HRESULT
        public const int S_NREC_WAIT = 0x00000002;  // Сервер обрабатывает запрос
        public const int S_NREC_UNDEF = 0x00000003; // Сервер не обрабатывает запрос

        // Операции
        public const ushort ACCOUNT_PARAM_GETBYDESCR = 5;  // Получение данных по описанию
        public const ushort ACCOUNT_PARAM_GETZONES = 6;    // Получение зон

        // Идентификатор протокола
        public const ushort ACCOUNT_IDENTIFIER = 0x9274;

        // Порт по умолчанию  
        public const int DEFAULT_PORT = 7120;

        // Типы данных (ТОЧНО как в C++)
        public const byte PARAM_TYPE_CURRENT = 1;  // Текущие данные
        public const byte PARAM_TYPE_MIN = 2;      // Минутные данные  
        public const byte PARAM_TYPE_HALF = 3;     // Получасовые данные
        public const byte PARAM_TYPE_DAY = 4;      // Суточные данные
        public const byte PARAM_TYPE_REG = 5;      // Регистры
        public const byte PARAM_TYPE_MONTH = 6;    // Месячные данные

        // Подтипы данных для получасовых (ТОЧНО как в C++)
        public const byte PARAM_HALF_VALUE = 1;    // Значение
        public const byte PARAM_HALF_MIN = 2;      // Минимум
        public const byte PARAM_HALF_MAX = 3;      // Максимум
        public const byte PARAM_HALF_AVER = 4;     // Среднее
        public const byte PARAM_HALF_SUM = 5;      // Сумма

        // Подтипы данных для минутных (ТОЧНО как в C++)
        public const byte PARAM_MIN_VALUE = 1;     // Значение
        public const byte PARAM_MIN_MIN = 2;       // Минимум
        public const byte PARAM_MIN_MAX = 3;       // Максимум
        public const byte PARAM_MIN_AVER = 4;      // Среднее
        public const byte PARAM_MIN_SUM = 5;       // Сумма

        // Подтипы данных для суточных (ТОЧНО как в C++)
        public const byte PARAM_DAY_VALUE = 1;     // Значение
        public const byte PARAM_DAY_MIN = 2;       // Минимум
        public const byte PARAM_DAY_MAX = 3;       // Максимум
        public const byte PARAM_DAY_AVER = 4;      // Среднее
        public const byte PARAM_DAY_SUM = 5;       // Сумма

        // Подтипы данных для текущих (ТОЧНО как в C++)
        public const byte PARAM_CURRENT_MIN = 1;      // Текущие минутные
        public const byte PARAM_CURRENT_HALF = 2;     // Получасовые минутные
        public const byte PARAM_CURRENT_DAY = 3;      // Получасовые суточные
        public const byte PARAM_CURRENT_LASTDAY = 4;  // Последний суточный
        public const byte PARAM_CURRENT_REG = 5;      // Регистры
        public const byte PARAM_CURRENT_LIMIT = 6;    // Лимиты
        public const byte PARAM_CURRENT_ZONE = 7;     // Зоны

        // Статусы параметров (ТОЧНО как в C++)
        public const byte PARAM_STATUS_OK = 0;
        public const byte PARAM_STATUS_BAD_TYPE = 1;
        public const byte PARAM_STATUS_BAD_SUBTYPE = 2;
        public const byte PARAM_STATUS_BAD_ITEM = 3;
        public const byte PARAM_STATUS_NO_DATA = 4;
        public const byte PARAM_STATUS_BAD_DATA = 5;
    }

    // Структура заголовка пакета (ТОЧНО как в C++)
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct NrecSockHeader
    {
        public ushort Ident;     // Идентификатор
        public ushort Oper;      // Операция
        public uint Length;      // Длина данных
        public int HResult;      // Результат операции (HRESULT)
        public ushort Crc;       // CRC данных
        public ushort Sum;       // Контрольная сумма заголовка
    }

    // Структура времени (ТОЧНО как TIMEREC в C++)
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct TimeRec
    {
        public byte Hundredth;   // bHandr - сотые секунды
        public byte Second;      // bSec - секунды
        public byte Minute;      // bMin - минуты
        public byte Hour;        // bHour - часы
        
        public TimeRec(byte hour = 0, byte min = 0, byte sec = 0, byte handr = 0)
        {
            Hour = hour;
            Minute = min;
            Second = sec;
            Hundredth = handr;
        }
    }

    // Структура даты (ТОЧНО как DATEREC в C++)
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct DateRec
    {
        public byte Day;         // bDay - день
        public byte Month;       // bMon - месяц
        public ushort Year;      // wYear - год
        
        public DateRec(ushort year = 0, byte mon = 0, byte day = 0)
        {
            Year = year;
            Month = mon;
            Day = day;
        }
    }

    // Структура даты и времени (ТОЧНО как DATETIMEREC в C++)
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct DateTimeRec
    {
        public TimeRec Time;     // time - время
        public DateRec Date;     // date - дата
        
        public DateTimeRec(DateTime dateTime)
        {
            Date = new DateRec((ushort)dateTime.Year, (byte)dateTime.Month, (byte)dateTime.Day);
            Time = new TimeRec((byte)dateTime.Hour, (byte)dateTime.Minute, (byte)dateTime.Second);
        }
        
        public DateTime ToDateTime()
        {
            return new DateTime(Date.Year, Date.Month, Date.Day, Time.Hour, Time.Minute, Time.Second);
        }
    }

    // Описание параметра для запроса (ТОЧНО как NRECACCOUNT_PARAM_DESCR в C++)
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct NrecAccountParamDescr
    {
        public uint Id;                 // DWORD id - ID точки учета
        public byte DataType;           // BYTE datatype - тип данных
        public byte DataSubtype;        // BYTE datasubtype - подтип данных
        public DateTimeRec DateTime;    // DATETIMEREC dt - дата и время
        public uint Zone;               // DWORD zone - зона
        public ushort NCuts;            // WORD ncuts - количество срезов
        public ushort NDays;            // WORD ndays - количество дней
        public uint AppParam;           // DWORD appparam - дополнительный параметр приложения
    }

    // Данные параметра в ответе сервера (ТОЧНО как NRECACCOUNT_PARAM_DATA в C++)
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct NrecAccountParamData
    {
        public uint Id;                 // DWORD id - ID точки учета
        public DateTimeRec DateTime;    // DATETIMEREC dt - дата и время
        public byte Status;             // BYTE status - статус данных
        public double Value;            // double value - значение

        public string GetStatusDescription()
        {
            return Status switch
            {
                NrecProtocolConstants.PARAM_STATUS_OK => "OK",
                NrecProtocolConstants.PARAM_STATUS_BAD_TYPE => "Неверный тип",
                NrecProtocolConstants.PARAM_STATUS_BAD_SUBTYPE => "Неверный подтип",
                NrecProtocolConstants.PARAM_STATUS_BAD_ITEM => "Неверный элемент",
                NrecProtocolConstants.PARAM_STATUS_NO_DATA => "Нет данных",
                NrecProtocolConstants.PARAM_STATUS_BAD_DATA => "Неверные данные",
                _ => $"Неизвестный статус: {Status}"
            };
        }
    }

    // Элемент зоны (если понадобится)
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct NrecAccountZoneItem
    {
        public uint Id;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 51)]
        public byte[] Name;

        public string GetName()
        {
            if (Name == null) return string.Empty;
            
            int nullIndex = Array.IndexOf(Name, (byte)0);
            int length = nullIndex >= 0 ? nullIndex : Name.Length;
            return System.Text.Encoding.GetEncoding(1251).GetString(Name, 0, length);
        }
    }

    // Классы для ответов API
    public class EnergyDataResponse
    {
        public bool Success { get; set; }
        public string? ErrorMessage { get; set; }
        public List<EnergyDataPoint> DataPoints { get; set; } = new List<EnergyDataPoint>();
    }

    public class EnergyDataPoint
    {
        public DateTime DateTime { get; set; }
        public double Value { get; set; }
        public byte Status { get; set; }
        public uint ChannelId { get; set; }
        public bool IsValid { get; set; }
        public string StatusDescription { get; set; } = "";
    }

    public class SystemZonesResponse
    {
        public bool Success { get; set; }
        public string? ErrorMessage { get; set; }
        public byte[]? RawData { get; set; }
    }
}