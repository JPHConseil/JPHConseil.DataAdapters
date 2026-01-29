using System.Globalization;

namespace System
{
    internal static class ISO8601Extensions
    {
        public static string DefaultISO8601Format { get; set; } = "yyyy-MM-ddTHH:mm:ss.fffffffZ";
        public static string ISO8601(this DateTime dt)
        {
            return dt.ToString(DefaultISO8601Format);
        }

        static readonly string[] iso8601Formats = { 
    // Basic formats
    "yyyyMMddTHHmmssfffffffZ",
    "yyyyMMddTHHmmssfffzzz",
    "yyyyMMddTHHmmssfffzz",
    "yyyyMMddTHHmmssfffZ",
    // Extended formats
    "yyyy-MM-ddTHH:mm:ss.fffffffZ",
    "yyyy-MM-ddTHH:mm:ss.fffzzz",
    "yyyy-MM-ddTHH:mm:ss.fffzz",
    "yyyy-MM-ddTHH:mm:ss.fffZ",
    // Basic formats
    "yyyyMMddTHHmmsszzz",
    "yyyyMMddTHHmmsszz",
    "yyyyMMddTHHmmssZ",
    // Extended formats
    "yyyy-MM-ddTHH:mm:sszzz",
    "yyyy-MM-ddTHH:mm:sszz",
    "yyyy-MM-ddTHH:mm:ssZ",
    };

        public static DateTime? UnISO8601(this string str, bool flexibleParse = true, bool nullAllowed = true)
        {
            if (null == str)
            {
                if (nullAllowed) return null;
                throw new ArgumentNullException();
            }

            try
            {
                return DateTime.ParseExact(str, DefaultISO8601Format, CultureInfo.InvariantCulture, DateTimeStyles.None | DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal);
            }
            catch
            {
                if (!flexibleParse)
                {
                    if (nullAllowed) return null;
                    throw;
                }

                try
                {
                    return DateTime.ParseExact(str, iso8601Formats, CultureInfo.InvariantCulture, DateTimeStyles.None | DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal);
                }
                catch
                {
                    if (nullAllowed) return null;
                    throw;
                }
            }
        }
    }
}
