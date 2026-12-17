using System.Globalization;

namespace HaeginBookstore.Utils;

public static class FormatHelper
{
    private static readonly CultureInfo ViCulture = new("vi-VN");

    public static string Currency(decimal amount) => string.Format(ViCulture, "{0:N0} đ", amount);

    public static string Number(decimal value) => string.Format(ViCulture, "{0:N0}", value);

    public static string Date(DateTime date) => date.ToString("dd/MM/yyyy");

    public static string DateTimeFull(DateTime date) => date.ToString("dd/MM/yyyy HH:mm");

    public static string EscapeCsv(string? value)
    {
        if (string.IsNullOrEmpty(value)) return string.Empty;
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n') || value.Contains('\r'))
            return $"\"{value.Replace("\"", "\"\"")}\"";
        return value;
    }
}
