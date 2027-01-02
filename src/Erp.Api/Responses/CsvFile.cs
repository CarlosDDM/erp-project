using System.Globalization;
using System.Text;

namespace Erp.Api.Responses;

/// <summary>CSV no formato que o Excel em português abre direto: ponto e vírgula, vírgula decimal e BOM.</summary>
public static class CsvFile
{
    private static readonly NumberFormatInfo Numbers = new() { NumberDecimalSeparator = ",", NumberGroupSeparator = "" };

    public static byte[] Write(IEnumerable<string> header, IEnumerable<object?[]> rows)
    {
        var text = new StringBuilder().AppendJoin(';', header.Select(Text)).Append("\r\n");

        foreach (var row in rows)
            text.AppendJoin(';', row.Select(Cell)).Append("\r\n");

        return [.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes(text.ToString())];
    }

    private static string Cell(object? value) => value switch
    {
        null => string.Empty,
        decimal number => number.ToString("0.####", Numbers),
        int number => number.ToString(CultureInfo.InvariantCulture),
        _ => Text(value.ToString() ?? string.Empty)
    };

    private static string Text(string value)
    {
        // Um nome iniciado por estes caracteres seria executado como fórmula pela planilha.
        if (value.Length > 0 && "=+-@\t\r".Contains(value[0]))
            value = "'" + value;

        return value.AsSpan().IndexOfAny(";\"\r\n") >= 0 ? $"\"{value.Replace("\"", "\"\"")}\"" : value;
    }
}
