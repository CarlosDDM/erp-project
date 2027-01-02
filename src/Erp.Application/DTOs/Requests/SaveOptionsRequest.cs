namespace Erp.Application.DTOs.Requests;

/// <summary>Campo nulo herda: a loja da opção geral, e a geral do padrão do sistema.</summary>
public sealed record SaveOptionsRequest(bool? AskOpeningCash, bool? CountCashOnClose, bool? CheckGoods = null);
