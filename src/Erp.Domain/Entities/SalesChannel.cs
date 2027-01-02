using Erp.Domain.Common;
using Erp.Domain.Enums;
using Erp.Domain.ReadModels;

namespace Erp.Domain.Entities;

/// <summary>Uma origem de pedidos de fora do PDV: uma loja virtual ou um aplicativo de força de vendas.</summary>
public sealed class SalesChannel
{
    public const int NameMaxLength = 60;
    public const int ExternalCodeMaxLength = 60;
    public const int SecretMinLength = 16;
    public const int SecretMaxLength = 200;

    public int Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public ChannelType Type { get; private set; }

    /// <summary>A loja que atende: preço, saldo e bloqueios são os dela.</summary>
    public int CompanyId { get; private set; }

    /// <summary>Quem assina as vendas e os movimentos de estoque do canal.</summary>
    public int UserId { get; private set; }

    public bool IsDisabled { get; private set; }

    /// <summary>Identifica o canal no endereço do webhook e dentro da chave; não é segredo.</summary>
    public string PublicId { get; private set; } = string.Empty;

    /// <summary>SHA-256 da chave; a chave em si nunca é gravada.</summary>
    public string ApiKeyHash { get; private set; } = string.Empty;

    /// <summary>Os últimos caracteres da chave, para saber qual está valendo.</summary>
    public string ApiKeyHint { get; private set; } = string.Empty;

    /// <summary>Segredo do webhook cifrado: precisa ser recuperado para conferir a assinatura.</summary>
    public string? ProtectedWebhookSecret { get; private set; }

    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    private readonly List<ChannelPayment> _payments = [];
    public IReadOnlyCollection<ChannelPayment> Payments => _payments.AsReadOnly();

    private SalesChannel() { }

    public static Result<SalesChannel> Create(string name, ChannelType type, int companyId, int userId, string publicId)
    {
        var channel = new SalesChannel { PublicId = publicId, CreatedAt = DateTime.UtcNow };
        var valid = channel.Update(name, type, companyId, userId);
        channel.UpdatedAt = null;

        return valid.IsSuccess ? Result<SalesChannel>.Ok(channel) : Result<SalesChannel>.Fail(valid.Error, valid.ErrorType);
    }

    public Result Update(string name, ChannelType type, int companyId, int userId)
    {
        name = name?.Trim() ?? string.Empty;

        if (name.Length is 0 or > NameMaxLength)
            return Result.Fail($"O nome do canal deve ter entre 1 e {NameMaxLength} caracteres.");

        if (!Enum.IsDefined(type))
            return Result.Fail("Tipo de canal inválido.");

        if (companyId <= 0)
            return Result.Fail("Escolha a loja que o canal atende.");

        if (userId <= 0)
            return Result.Fail("Escolha o responsável pelas vendas do canal.");

        Name = name;
        Type = type;
        CompanyId = companyId;
        UserId = userId;
        UpdatedAt = DateTime.UtcNow;
        return Result.Ok();
    }

    /// <summary>O mapa inteiro: o que não vier deixa de valer. Códigos comparados sem diferenciar maiúsculas.</summary>
    public Result SetPayments(IReadOnlyCollection<ChannelPaymentDetail> payments)
    {
        var codes = payments.Select(p => (p?.ExternalCode ?? string.Empty).Trim().ToLowerInvariant()).ToList();

        if (codes.Any(c => c.Length is 0 or > ExternalCodeMaxLength))
            return Result.Fail($"Cada código de pagamento deve ter entre 1 e {ExternalCodeMaxLength} caracteres.");

        if (codes.Distinct().Count() != codes.Count)
            return Result.Fail("Informe cada código de pagamento apenas uma vez.");

        if (payments.Any(p => !Enum.IsDefined(p.Method)))
            return Result.Fail("Forma de pagamento inválida.");

        _payments.RemoveAll(p => !codes.Contains(p.ExternalCode));

        foreach (var payment in payments)
        {
            var code = payment.ExternalCode.Trim().ToLowerInvariant();
            var existing = _payments.FirstOrDefault(p => p.ExternalCode == code);

            if (existing is null)
                _payments.Add(new ChannelPayment(code, payment.Method));
            else
                existing.Change(payment.Method);
        }

        UpdatedAt = DateTime.UtcNow;
        return Result.Ok();
    }

    public OrderPaymentMethod? PaymentMethodFor(string? externalCode)
    {
        var code = (externalCode ?? string.Empty).Trim().ToLowerInvariant();
        return _payments.FirstOrDefault(p => p.ExternalCode == code)?.Method;
    }

    public void SetApiKey(string hash, string hint)
    {
        ApiKeyHash = hash;
        ApiKeyHint = hint;
        UpdatedAt = DateTime.UtcNow;
    }

    public void SetWebhookSecret(string protectedSecret)
    {
        ProtectedWebhookSecret = protectedSecret;
        UpdatedAt = DateTime.UtcNow;
    }

    public void SetEnabled(bool enabled)
    {
        IsDisabled = !enabled;
        UpdatedAt = DateTime.UtcNow;
    }
}

/// <summary>Como o canal chama uma forma de pagamento.</summary>
public sealed class ChannelPayment
{
    public int Id { get; private set; }
    public int ChannelId { get; private set; }
    public string ExternalCode { get; private set; } = string.Empty;
    public OrderPaymentMethod Method { get; private set; }

    private ChannelPayment() { }

    internal ChannelPayment(string externalCode, OrderPaymentMethod method)
    {
        ExternalCode = externalCode;
        Method = method;
    }

    internal void Change(OrderPaymentMethod method) => Method = method;
}
