using System.Text.Json.Serialization;

namespace Erp.Domain.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum InboundAttemptResult
{
    Sold = 1,
    Canceled = 2,
    Waiting = 3,
    Failed = 4,
    Retry = 5,
    Ignored = 6,
    Approved = 7,
    Rejected = 8,
    Reprocess = 9,
    Reviewed = 10
}
