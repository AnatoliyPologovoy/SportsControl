using System;
using System.Globalization;

namespace SportsAccounting
{
    public static class InputRules
    {
        public static string FormatResult(object value, string resultType, string unit)
        {
            if (value == null || value == DBNull.Value) return "—";
            double number = Convert.ToDouble(value, CultureInfo.InvariantCulture);
            string text;
            if (resultType == "TIME")
            {
                if (number >= 3600)
                {
                    int h = (int)(number / 3600);
                    int m = (int)((number - h * 3600) / 60);
                    double s = number - h * 3600 - m * 60;
                    text = String.Format(CultureInfo.InvariantCulture, "{0}:{1:00}:{2:00.00}", h, m, s);
                }
                else if (number >= 60)
                {
                    int m = (int)(number / 60);
                    double s = number - m * 60;
                    text = String.Format(CultureInfo.InvariantCulture, "{0}:{1:00.00}", m, s);
                }
                else
                {
                    text = String.Format(CultureInfo.InvariantCulture, "{0:0.00}", number);
                }
                text = text.Replace('.', ',');
            }
            else
            {
                text = number.ToString("0.##", CultureInfo.InvariantCulture).Replace('.', ',');
            }
            return (text + " " + (unit ?? String.Empty)).Trim();
        }

        public static double ParseResult(string valueText, string resultType)
        {
            string text = (valueText ?? String.Empty).Trim().Replace(" ", String.Empty).Replace(',', '.');
            if (text.Length == 0) throw new ArgumentException("Введите результат.");
            if (resultType == "TIME" && text.Contains(":"))
            {
                string[] parts = text.Split(':');
                if (parts.Length == 2)
                {
                    double seconds = double.Parse(parts[1], CultureInfo.InvariantCulture);
                    if (seconds < 0 || seconds >= 60) throw new ArgumentException("Секунды должны быть в диапазоне 0–59,99.");
                    return Convert.ToDouble(parts[0], CultureInfo.InvariantCulture) * 60 + seconds;
                }
                if (parts.Length == 3)
                {
                    int minutes = int.Parse(parts[1], CultureInfo.InvariantCulture);
                    double seconds = double.Parse(parts[2], CultureInfo.InvariantCulture);
                    if (minutes < 0 || minutes >= 60) throw new ArgumentException("Проверьте минуты.");
                    if (seconds < 0 || seconds >= 60) throw new ArgumentException("Проверьте секунды.");
                    return Convert.ToDouble(parts[0], CultureInfo.InvariantCulture) * 3600 + minutes * 60 + seconds;
                }
                throw new ArgumentException("Время записывайте как ММ:СС,СС или ЧЧ:ММ:СС,СС.");
            }
            double result;
            if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out result))
                throw new ArgumentException("Результат должен быть числом.");
            if (result <= 0) throw new ArgumentException("Результат должен быть больше нуля.");
            return result;
        }

        public static string IsoDate(object value)
        {
            if (value == null || value == DBNull.Value) return null;
            if (value is DateTime) return ((DateTime)value).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            string text = Convert.ToString(value, CultureInfo.InvariantCulture);
            DateTime date;
            if (DateTime.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date))
                return date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            return text;
        }

        public static DateTime? DateOrNull(object value)
        {
            if (value == null || value == DBNull.Value) return null;
            string text = Convert.ToString(value, CultureInfo.InvariantCulture);
            DateTime date;
            if (DateTime.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date))
                return date;
            if (DateTime.TryParse(text, CultureInfo.CurrentCulture, DateTimeStyles.None, out date)) return date;
            return null;
        }

        public static string DateText(object value)
        {
            DateTime? date = DateOrNull(value);
            return date.HasValue ? date.Value.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture) : "—";
        }

        public static string DateText(DateTime value)
        {
            return value.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);
        }

        public static string PeriodText(object start, object end)
        {
            string a = DateText(start);
            string b = DateText(end);
            return a == b ? a : a + "–" + b;
        }

        public static int AgeOn(object birthValue, DateTime onDate)
        {
            DateTime? birth = DateOrNull(birthValue);
            if (!birth.HasValue) return 0;
            int age = onDate.Year - birth.Value.Year;
            if (onDate.Month < birth.Value.Month || (onDate.Month == birth.Value.Month && onDate.Day < birth.Value.Day)) age--;
            return age;
        }

        public static string GenderRu(object value)
        {
            string g = Convert.ToString(value);
            if (g == "M") return "мужской";
            if (g == "F") return "женский";
            if (g == "MIX") return "смешанная";
            return g;
        }

        public static string EventGender(object value)
        {
            string g = Convert.ToString(value);
            if (g == "M") return "мужчины";
            if (g == "F") return "женщины";
            if (g == "MIX") return "смешанная";
            return g;
        }

        public static string EventGenderShort(object value)
        {
            string g = Convert.ToString(value);
            if (g == "M") return "муж.";
            if (g == "F") return "жен.";
            if (g == "MIX") return "смеш.";
            return g;
        }

        public static string AgeGroupText(object activeValue, object ageValue)
        {
            bool active = activeValue != null && activeValue != DBNull.Value && Convert.ToInt32(activeValue) != 0;
            return active ? "действует" : "архив";
        }

        public static string NullText(object value)
        {
            return value == null || value == DBNull.Value ? "—" : Convert.ToString(value);
        }

        public static long? AsLong(object value)
        {
            if (value == null || value == DBNull.Value) return null;
            return Convert.ToInt64(value);
        }

        public static string FormatPenalty(object value)
        {
            if (value == null || value == DBNull.Value) return "—";
            double n = Convert.ToDouble(value, CultureInfo.InvariantCulture);
            if (n == 0) return "—";
            return n.ToString("0.#", CultureInfo.InvariantCulture).Replace('.', ',');
        }
    }
}
