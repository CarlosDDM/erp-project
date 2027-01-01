using System.Security.Cryptography;
using System.Text;
using Erp.Application.Integrations;
using Erp.Domain.Enums;

namespace Erp.Application.Tests.Integrations;

public sealed class IncomingOrderTests
{
    private const string Woo = """
        {"id":727,"number":"A-727","status":"processing","currency":"BRL","date_modified_gmt":"2027-01-01T15:30:00",
         "total":"47.40","shipping_total":"10.00","shipping_tax":"0.00","payment_method":"woo-pix",
         "billing":{"first_name":"João \"Zé\"","last_name":"Conceição","email":"joao@exemplo.com","phone":"11 99999-0000",
                    "address_1":"Rua das Acácias, 10","city":"São Paulo","state":"SP","postcode":"01000-000"},
         "shipping":{"address_1":""},
         "fee_lines":[{"total":"-2.60","total_tax":"0.00"}],
         "line_items":[
           {"name":"Café 500g","product_id":10,"variation_id":0,"quantity":3,"subtotal":"30.00","total":"30.00",
            "total_tax":"0.00","sku":"SKU1","global_unique_id":"7890000000017","price":10},
           {"name":"Açúcar","product_id":11,"variation_id":12,"quantity":3,"subtotal":"10.00","total":"10.00",
            "sku":"SKU2","price":3.3333333333333}]}
        """;

    [Fact]
    public void Woo_DeveTraduzirValoresExatosComTaxaNegativaEAcentos()
    {
        var order = WooCommerceOrder.Translate("order.created", Woo).Value!;

        Assert.Equal(("727", "A-727", ChannelOrderState.Paid), (order.Number, order.Reference, order.State));
        Assert.Equal("João \"Zé\" Conceição", order.BuyerName);
        Assert.Contains("Rua das Acácias", order.BuyerAddress);
        Assert.Equal((47.40m, 10m, 0m), (order.Total, order.Shipping, order.Fees));
        Assert.Null(order.Problem);
        Assert.Equal(["10", "12"], order.Items!.Select(i => i.ExternalCode));
        Assert.Equal("7890000000017", order.Items![0].Barcode);

        // Itens já com o desconto da taxa: fecham com o total menos o frete.
        var lines = order.Items.Sum(i => decimal.Round(i.Quantity * i.UnitPrice, 2, MidpointRounding.AwayFromZero) - i.Discount);
        Assert.Equal(37.40m, lines);
        Assert.Equal(new DateTime(2027, 1, 1, 15, 30, 0, DateTimeKind.Utc), order.UpdatedAt);
    }

    [Theory]
    [InlineData("pending", null, ChannelOrderState.AwaitingPayment)]
    [InlineData("on-hold", null, ChannelOrderState.AwaitingPayment)]
    [InlineData("completed", null, ChannelOrderState.Paid)]
    [InlineData("cancelled", null, ChannelOrderState.Canceled)]
    [InlineData("failed", null, ChannelOrderState.Canceled)]
    [InlineData("refunded", null, ChannelOrderState.Refunded)]
    [InlineData("enviado", "2027-01-01T10:00:00", ChannelOrderState.Paid)]
    [InlineData("separando", null, ChannelOrderState.AwaitingPayment)]
    public void Woo_Situacoes(string status, string? paidAt, ChannelOrderState state)
    {
        var paid = paidAt is null ? "" : $",\"date_paid_gmt\":\"{paidAt}\"";

        Assert.Equal(state,
            WooCommerceOrder.Translate("order.updated", $"{{\"id\":1,\"status\":\"{status}\"{paid}}}").Value!.State);
    }

    [Fact]
    public void Woo_ExclusaoRascunhoERestauracao()
    {
        var deleted = WooCommerceOrder.Translate("order.deleted", "{\"id\":9}").Value!;
        Assert.True(deleted.OnlyState);
        Assert.Equal(ChannelOrderState.Canceled, deleted.State);
        Assert.Null(WooCommerceOrder.Translate("order.created", "{\"id\":9,\"status\":\"checkout-draft\"}").Value);
        Assert.True(WooCommerceOrder.Translate("order.restored", "{\"id\":9,\"status\":\"processing\"}").Value!.Restored);
    }

    [Theory]
    [InlineData("isto não é json")]
    [InlineData("[1,2]")]
    [InlineData("{\"status\":\"processing\"}")]
    [InlineData("{\"id\":\"abc\"}")]
    public void Woo_SemNumeroDePedido_DeveFalhar(string payload)
        => Assert.True(WooCommerceOrder.Translate("order.created", payload).IsFailure);

    [Fact]
    public void Woo_ValorAbsurdo_GuardaComProblema()
    {
        var order = WooCommerceOrder.Translate("order.created",
            "{\"id\":1,\"status\":\"processing\",\"total\":\"1e20\",\"line_items\":[{\"quantity\":0}]}").Value!;

        Assert.NotNull(order.Problem);
    }

    [Fact]
    public void Assinatura_SoValeParaOsMesmosBytesEOMesmoSegredo()
    {
        var body = Encoding.UTF8.GetBytes(Woo);
        var signature = Convert.ToBase64String(HMACSHA256.HashData(Encoding.UTF8.GetBytes("segredo-do-webhook"), body));

        Assert.True(WooCommerceOrder.IsSignatureValid(body, signature, "segredo-do-webhook"));
        Assert.False(WooCommerceOrder.IsSignatureValid(body, signature, "outro-segredo"));
        Assert.False(WooCommerceOrder.IsSignatureValid(Encoding.UTF8.GetBytes(Woo + " "), signature, "segredo-do-webhook"));
        Assert.False(WooCommerceOrder.IsSignatureValid(body, null, "segredo-do-webhook"));
        Assert.False(WooCommerceOrder.IsSignatureValid(body, "não é base64", "segredo-do-webhook"));
        Assert.False(WooCommerceOrder.IsSignatureValid(body, new string('A', 400), "segredo-do-webhook"));
    }

    [Fact]
    public void Chave_SoConfereComOResumoDela()
    {
        var publicId = ChannelKeys.NewPublicId();
        var (key, hash, hint) = ChannelKeys.Create(publicId);

        Assert.Equal(publicId, ChannelKeys.PublicIdOf(key));
        Assert.True(ChannelKeys.Matches(key, hash));
        Assert.False(ChannelKeys.Matches(ChannelKeys.Create(publicId).Key, hash));
        Assert.DoesNotContain(key, hash);
        Assert.EndsWith(hint, key);
        Assert.Null(ChannelKeys.PublicIdOf("erp_curto_x"));
        Assert.Null(ChannelKeys.PublicIdOf(null));
    }

    [Fact]
    public void EntradaComum_ValidaOEssencialEAnotaValorQueNaoCabe()
    {
        var request = new ExternalOrderRequest("10", ChannelOrderState.Paid,
            Items: [new ExternalItem("a", null, null, "789", "Café\0 moído", 1.23456m, 10m)]);

        var order = request.ToIncoming("{}").Value!;

        Assert.NotNull(order.Problem);
        Assert.Equal("Café moído", order.Items![0].Name);
        Assert.True((request with { Number = " " }).ToIncoming("{}").IsFailure);
        Assert.True((request with { Number = new string('9', 61) }).ToIncoming("{}").IsFailure);
        Assert.True((request with { Status = null }).ToIncoming("{}").IsFailure);
    }
}
