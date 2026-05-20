using System.Globalization;
using System.Text;
using StudentBudgetSystem.Models;

namespace StudentBudgetSystem.Helpers
{
    public static class CsvExportHelper
    {
        public static byte[] ToCsvBytes(IEnumerable<Expense> expenses)
        {
            var sb = new StringBuilder();
            sb.AppendLine("Title,Amount,Category,Date,Notes");

            foreach (var e in expenses)
            {
                sb.AppendLine(string.Join(",",
                    Escape(e.Title),
                    e.Amount.ToString(CultureInfo.InvariantCulture),
                    Escape(e.Category),
                    e.Date.ToString("yyyy-MM-dd"),
                    Escape(e.Notes ?? "")));
            }

            return Encoding.UTF8.GetBytes(sb.ToString());
        }

        private static string Escape(string value)
        {
            if (value.Contains('"') || value.Contains(',') || value.Contains('\n'))
                return $"\"{value.Replace("\"", "\"\"")}\"";
            return value;
        }
    }
}
