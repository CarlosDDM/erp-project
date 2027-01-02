using Erp.Domain.Enums;

namespace Erp.Domain.Inputs;

public sealed record InboundFilter(
    int? CompanyId = null,
    int? ChannelId = null,
    InboundOrderStatus? Status = null,
    bool OnlyProblems = false,
    string? Search = null);
