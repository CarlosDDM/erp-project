using System.Text.RegularExpressions;
using Erp.Domain.Common;

namespace Erp.Domain.Entities;

public sealed class Supplier
{
    private const int CnpjLength = 14;
    private const int EmailMaxLength = 150;
    private static readonly Regex EmailPattern = new(@"^[^@\s]+@[^@\s.]+(\.[^@\s.]+)+$", RegexOptions.Compiled);

    public int Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Cnpj { get; private set; } = string.Empty;
    public string Phone { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }
    public bool IsDisabled { get; private set; }

    private readonly List<SupplierPurchasing> _suppliersPurchasing = [];
    public IReadOnlyCollection<SupplierPurchasing> SupplierPurchasings => _suppliersPurchasing.AsReadOnly();

    private Supplier() { }

    /// <summary>O CNPJ deve chegar normalizado (sem máscara); os dígitos verificadores são validados pela aplicação.</summary>
    public static Result<Supplier> Create(string name, string cnpj, string phone, string email)
    {
        var supplier = new Supplier();
        var applied = supplier.Apply(name, cnpj, phone, email);

        if (applied.IsFailure)
            return Result<Supplier>.Fail(applied.Error, applied.ErrorType);

        supplier.CreatedAt = DateTime.UtcNow;

        return Result<Supplier>.Ok(supplier);
    }

    public Result Update(string name, string cnpj, string phone, string email)
    {
        var applied = Apply(name, cnpj, phone, email);

        if (applied.IsSuccess)
            this.UpdatedAt = DateTime.UtcNow;

        return applied;
    }

    public Result Disable()
    {
        if (this.IsDisabled)
            return Result.Fail("O fornecedor já está inativo.");

        this.IsDisabled = true;
        this.UpdatedAt = DateTime.UtcNow;

        return Result.Ok();
    }

    public Result Enable()
    {
        if (!this.IsDisabled)
            return Result.Fail("O fornecedor já está ativo.");

        this.IsDisabled = false;
        this.UpdatedAt = DateTime.UtcNow;

        return Result.Ok();
    }

    // Valida tudo antes de atribuir: uma falha não deixa a entidade parcialmente alterada.
    private Result Apply(string name, string cnpj, string phone, string email)
    {
        var trimmedName = name?.Trim();

        if (string.IsNullOrEmpty(trimmedName) || trimmedName.Length > 100)
            return Result.Fail("O nome deve ter entre 1 e 100 caracteres.");

        if (cnpj is null || cnpj.Length != CnpjLength || !cnpj.All(c => char.IsAsciiDigit(c) || char.IsAsciiLetterUpper(c)))
            return Result.Fail("CNPJ inválido.");

        var normalizedPhone = NormalizePhone(phone);

        if (normalizedPhone.Length is < 10 or > 11 || !normalizedPhone.All(char.IsAsciiDigit))
            return Result.Fail("O telefone deve ter DDD e número, com 10 ou 11 dígitos.");

        var normalizedEmail = email?.Trim().ToLowerInvariant();

        if (string.IsNullOrEmpty(normalizedEmail) || normalizedEmail.Length > EmailMaxLength || !EmailPattern.IsMatch(normalizedEmail))
            return Result.Fail("E-mail inválido.");

        this.Name = trimmedName;
        this.Cnpj = cnpj;
        this.Phone = normalizedPhone;
        this.Email = normalizedEmail;

        return Result.Ok();
    }

    private static string NormalizePhone(string? phone)
    {
        var digits = new string((phone ?? string.Empty)
            .Where(c => c is not ('(' or ')' or '-') && !char.IsWhiteSpace(c))
            .ToArray());

        // Só o prefixo com "+" é removido: 55 sem ele é um DDD válido.
        return digits.StartsWith("+55", StringComparison.Ordinal) ? digits[3..] : digits;
    }
}
