using MediatR;
using Erp.Application.Commands.Users;
using Erp.Application.Interfaces;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Domain.Interfaces;
using Erp.Domain.ReadModels;

namespace Erp.Application.Integrations;

public sealed record ChannelPaymentRequest(string ExternalCode, OrderPaymentMethod Method);

public sealed record SaveChannelRequest(string Name, ChannelType Type, int CompanyId, int UserId,
    List<ChannelPaymentRequest>? Payments = null);

public sealed record SetChannelSecretRequest(string Secret);

/// <summary>Sem Id cria o canal, já com a chave.</summary>
public sealed record SaveChannelCommand(int? Id, SaveChannelRequest Channel) : IRequest<Result<SavedChannelResponse>>;

public sealed record RotateChannelKeyCommand(int Id) : IRequest<Result<SavedChannelResponse>>;

public sealed record SetChannelSecretCommand(int Id, string Secret) : IRequest<Result>;

public sealed record SetChannelEnabledCommand(int Id, bool Enabled) : IRequest<Result>;

public sealed record ListChannelsQuery : IRequest<Result<List<ChannelResponse>>>;

internal static class ChannelRules
{
    public static Result NotFound(int id) => Result.Fail($"Canal {id} não encontrado.", ErrorType.NotFound);
}

public sealed class SaveChannelHandler : IRequestHandler<SaveChannelCommand, Result<SavedChannelResponse>>
{
    private readonly ISalesChannelRepository _repository;
    private readonly ICompanyRepository _companyRepository;
    private readonly IUserRepository _userRepository;
    private readonly IUnitOfWork _unitOfWork;

    public SaveChannelHandler(ISalesChannelRepository repository, ICompanyRepository companyRepository,
        IUserRepository userRepository, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _companyRepository = companyRepository;
        _userRepository = userRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<SavedChannelResponse>> Handle(SaveChannelCommand command, CancellationToken ct)
    {
        var request = command.Channel;
        SalesChannel channel;
        string? key = null;

        if (command.Id is int id)
        {
            var existing = await _repository.FindForUpdateAsync(id, ct);

            if (existing is null)
                return Fail(ChannelRules.NotFound(id));

            var updated = existing.Update(request.Name, request.Type, request.CompanyId, request.UserId);

            if (updated.IsFailure)
                return Fail(updated);

            channel = existing;
        }
        else
        {
            var created = SalesChannel.Create(request.Name, request.Type, request.CompanyId, request.UserId,
                ChannelKeys.NewPublicId());

            if (created.IsFailure)
                return Fail(created);

            channel = created.Value!;
            var (newKey, hash, hint) = ChannelKeys.Create(channel.PublicId);
            channel.SetApiKey(hash, hint);
            key = newKey;
        }

        var company = await _companyRepository.ValidateCompanyAsync(channel.CompanyId, ct);

        if (company.IsFailure)
            return Fail(company);

        var user = await _userRepository.ValidateActiveUserAsync(channel.UserId, ct);

        if (user.IsFailure)
            return Fail(user);

        if (await _repository.NameExistsAsync(channel.Name, command.Id, ct))
            return Fail(Result.Fail("Já existe um canal com este nome.", ErrorType.Conflict));

        var payments = channel.SetPayments((request.Payments ?? [])
            .Select(p => p is null ? null! : new ChannelPaymentDetail(p.ExternalCode, p.Method))
            .ToList());

        if (payments.IsFailure)
            return Fail(payments);

        if (command.Id is null)
            _repository.Add(channel);

        var saved = await _unitOfWork.SaveChangesAsync(ct);

        return saved.IsFailure
            ? Fail(saved)
            : Result<SavedChannelResponse>.Ok(new SavedChannelResponse(channel.Id, key));
    }

    private static Result<SavedChannelResponse> Fail(Result result)
        => Result<SavedChannelResponse>.Fail(result.Error, result.ErrorType);
}

public sealed class RotateChannelKeyHandler : IRequestHandler<RotateChannelKeyCommand, Result<SavedChannelResponse>>
{
    private readonly ISalesChannelRepository _repository;
    private readonly IUnitOfWork _unitOfWork;

    public RotateChannelKeyHandler(ISalesChannelRepository repository, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<SavedChannelResponse>> Handle(RotateChannelKeyCommand command, CancellationToken ct)
    {
        var channel = await _repository.FindForUpdateAsync(command.Id, ct);

        if (channel is null)
            return Result<SavedChannelResponse>.Fail(ChannelRules.NotFound(command.Id).Error, ErrorType.NotFound);

        var (key, hash, hint) = ChannelKeys.Create(channel.PublicId);
        channel.SetApiKey(hash, hint);

        var saved = await _unitOfWork.SaveChangesAsync(ct);

        return saved.IsFailure
            ? Result<SavedChannelResponse>.Fail(saved.Error, saved.ErrorType)
            : Result<SavedChannelResponse>.Ok(new SavedChannelResponse(channel.Id, key));
    }
}

public sealed class SetChannelSecretHandler : IRequestHandler<SetChannelSecretCommand, Result>
{
    private readonly ISalesChannelRepository _repository;
    private readonly ISecretProtector _protector;
    private readonly IUnitOfWork _unitOfWork;

    public SetChannelSecretHandler(ISalesChannelRepository repository, ISecretProtector protector, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _protector = protector;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(SetChannelSecretCommand command, CancellationToken ct)
    {
        var secret = command.Secret?.Trim() ?? string.Empty;

        if (secret.Length is < SalesChannel.SecretMinLength or > SalesChannel.SecretMaxLength)
            return Result.Fail(
                $"O segredo do webhook deve ter entre {SalesChannel.SecretMinLength} e {SalesChannel.SecretMaxLength} caracteres.");

        var channel = await _repository.FindForUpdateAsync(command.Id, ct);

        if (channel is null)
            return ChannelRules.NotFound(command.Id);

        channel.SetWebhookSecret(_protector.Protect(secret));

        return await _unitOfWork.SaveChangesAsync(ct);
    }
}

public sealed class SetChannelEnabledHandler : IRequestHandler<SetChannelEnabledCommand, Result>
{
    private readonly ISalesChannelRepository _repository;
    private readonly IUnitOfWork _unitOfWork;

    public SetChannelEnabledHandler(ISalesChannelRepository repository, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(SetChannelEnabledCommand command, CancellationToken ct)
    {
        var channel = await _repository.FindForUpdateAsync(command.Id, ct);

        if (channel is null)
            return ChannelRules.NotFound(command.Id);

        channel.SetEnabled(command.Enabled);

        return await _unitOfWork.SaveChangesAsync(ct);
    }
}

public sealed class ListChannelsHandler : IRequestHandler<ListChannelsQuery, Result<List<ChannelResponse>>>
{
    private readonly ISalesChannelRepository _repository;
    private readonly ISecretProtector _protector;

    public ListChannelsHandler(ISalesChannelRepository repository, ISecretProtector protector)
    {
        _repository = repository;
        _protector = protector;
    }

    public async Task<Result<List<ChannelResponse>>> Handle(ListChannelsQuery query, CancellationToken ct)
        => Result<List<ChannelResponse>>.Ok((await _repository.ListAsync(ct))
            .Select(c => new ChannelResponse(c.Id, c.Name, c.Type, c.CompanyId, c.CompanyName, c.UserId, c.UserName,
                c.IsDisabled, c.PublicId, c.ApiKeyHint, c.ProtectedWebhookSecret is not null,
                // Só diz se dá para ler: o segredo não sai do servidor.
                c.ProtectedWebhookSecret is not null && _protector.Unprotect(c.ProtectedWebhookSecret) is null,
                c.Payments, c.CreatedAt))
            .ToList());
}
