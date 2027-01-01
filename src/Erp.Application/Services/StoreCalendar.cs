namespace Erp.Application.Services;

/// <summary>Converte as datas da loja para os instantes em UTC gravados no banco.</summary>
public sealed class StoreCalendar
{
    public const string DefaultTimeZone = "America/Sao_Paulo";

    private readonly TimeZoneInfo _timeZone;

    public StoreCalendar(string? timeZoneId = null)
    {
        this.TimeZoneId = string.IsNullOrWhiteSpace(timeZoneId) ? DefaultTimeZone : timeZoneId;
        _timeZone = TimeZoneInfo.FindSystemTimeZoneById(this.TimeZoneId);
    }

    public string TimeZoneId { get; }

    public DateTime StartOfDay(DateOnly date)
    {
        var midnight = date.ToDateTime(TimeOnly.MinValue);

        // No antigo horário de verão o dia começava à 1h: a meia-noite não existia.
        if (_timeZone.IsInvalidTime(midnight))
            midnight = midnight.AddHours(1);

        return TimeZoneInfo.ConvertTimeToUtc(midnight, _timeZone);
    }
}
