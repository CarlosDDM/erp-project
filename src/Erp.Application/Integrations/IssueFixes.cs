using Erp.Domain.Enums;

namespace Erp.Application.Integrations;

/// <summary>O que fazer em cada código de erro, em uma frase.</summary>
public static class IssueFixes
{
    public static string For(IntegrationErrorCode code) => code switch
    {
        IntegrationErrorCode.PayloadInvalid => "Confira o que o canal está enviando e mande o pedido de novo.",
        IntegrationErrorCode.NoItems => "Confira o pedido no canal: ele precisa ter pelo menos um produto.",
        IntegrationErrorCode.ProductNotFound =>
            "Cadastre o produto, ou coloque nele o mesmo código de barras ou SKU do canal, e processe de novo.",
        IntegrationErrorCode.ProductWithoutPrice => "Defina o preço do produto e processe de novo.",
        IntegrationErrorCode.PriceMismatch => "Aprove para vender pelo preço do pedido, ou recuse.",
        IntegrationErrorCode.InsufficientStock => "Dê entrada no estoque da loja e processe de novo.",
        IntegrationErrorCode.SaleBlocked => "Libere a venda do produto nesta loja, ou recuse o pedido.",
        IntegrationErrorCode.InvalidQuantity => "Corrija a quantidade no canal ou o tipo do produto no cadastro.",
        IntegrationErrorCode.InvalidValue => "Corrija os valores do pedido no canal.",
        IntegrationErrorCode.TotalMismatch =>
            "Confira o total no canal. Se ele tiver uma cobrança ou desconto que não vem nos itens, registre a venda à mão e descarte este pedido.",
        IntegrationErrorCode.PaymentNotMapped =>
            "Diga no cadastro do canal a que forma de pagamento esse código corresponde e processe de novo.",
        IntegrationErrorCode.CurrencyNotSupported => "O sistema só vende em reais. Recuse o pedido.",
        IntegrationErrorCode.StoreUnavailable => "Reative a loja do canal, ou troque a loja no cadastro do canal.",
        IntegrationErrorCode.UserUnavailable => "Escolha outro responsável no cadastro do canal.",
        IntegrationErrorCode.ChannelDisabled => "Ative o canal e processe de novo.",
        IntegrationErrorCode.TemporaryFailure => "Processe de novo. Se continuar, chame o suporte.",
        IntegrationErrorCode.PriceDifference => "O preço cobrado no canal foi mantido. Confira o preço do canal.",
        IntegrationErrorCode.ChangedAfterSale => "Compare com a venda e ajuste à mão, se precisar.",
        IntegrationErrorCode.CanceledWithReturns => "A venda tem devolução. Confira a venda e resolva à mão.",
        IntegrationErrorCode.ReactivatedAfterCancel =>
            "A venda foi cancelada e não é refeita sozinha. Se o pedido vale, registre a venda no PDV.",
        IntegrationErrorCode.RefundedInChannel => "Registre a devolução ou o cancelamento da venda, se for o caso.",
        IntegrationErrorCode.QuantityNotMultiple =>
            "Acerte a quantidade no canal, ou mude o múltiplo de venda no cadastro do produto, e processe de novo.",
        _ => "Confira o pedido."
    };
}
