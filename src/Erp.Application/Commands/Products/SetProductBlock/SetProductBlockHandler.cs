using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Application.Commands.Users;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Interfaces;

namespace Erp.Application.Commands.Products.SetProductBlock;

public sealed class SetProductBlockHandler : IRequestHandler<SetProductBlockCommand, Result>
{
    private readonly IProductBlockRepository _repository;
    private readonly IProductRepository _productRepository;
    private readonly ICompanyRepository _companyRepository;
    private readonly IUserRepository _userRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<SetProductBlockHandler> _logger;

    public SetProductBlockHandler(
        IProductBlockRepository repository,
        IProductRepository productRepository,
        ICompanyRepository companyRepository,
        IUserRepository userRepository,
        IUnitOfWork unitOfWork,
        ILogger<SetProductBlockHandler> logger)
    {
        _repository = repository;
        _productRepository = productRepository;
        _companyRepository = companyRepository;
        _userRepository = userRepository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Result> Handle(SetProductBlockCommand command, CancellationToken ct)
    {
        _logger.LogInformation("Alterando o bloqueio {Type} do produto {ProductId} pelo usuário {UserId}",
            command.Type, command.ProductId, command.UserId);

        var companyIds = (command.CompanyIds ?? []).Distinct().ToList();

        if (command.AllCompanies && companyIds.Count > 0)
            return Fail(Result.Fail("Bloqueie todas as lojas ou escolha quais, não as duas coisas."));

        var product = (await _productRepository.ListByIdsAsync([command.ProductId], ct)).FirstOrDefault();

        if (product is null)
            return Fail(Result.Fail($"Produto {command.ProductId} não encontrado.", ErrorType.NotFound));

        var user = await _userRepository.ValidateActiveUserAsync(command.UserId, ct);

        if (user.IsFailure)
            return Fail(user);

        var existing = await _repository.FindForUpdateAsync(command.ProductId, command.Type, ct);
        List<int?> wanted = command.AllCompanies ? [null] : companyIds.Select(id => (int?)id).ToList();

        foreach (var companyId in companyIds)
        {
            var company = await _companyRepository.FirstOrDefaultAsync(companyId, ct);

            if (company is null)
                return Fail(Result.Fail($"Empresa {companyId} não encontrada.", ErrorType.NotFound));

            // Quem já estava bloqueada continua na lista mesmo que a loja tenha sido desabilitada depois.
            if (company.IsDisabled && existing.All(b => b.CompanyId != companyId))
                return Fail(Result.Fail($"A empresa {companyId} está inativa."));
        }

        foreach (var block in existing)
        {
            if (!wanted.Contains(block.CompanyId))
            {
                _repository.Remove(block);
                continue;
            }

            var changed = block.ChangeReason(command.Reason, command.UserId);

            if (changed.IsFailure)
                return Fail(changed);
        }

        foreach (var companyId in wanted.Where(id => existing.All(b => b.CompanyId != id)))
        {
            var created = ProductBlock.Create(command.ProductId, command.Type, companyId, command.Reason, command.UserId);

            if (created.IsFailure)
                return Fail(created);

            _repository.Add(created.Value!);
        }

        // Desbloquear apaga o registro: sem isto, os canais que pedem só os alterados não ficariam sabendo.
        (await _productRepository.FindForUpdateAsync(command.ProductId, ct))?.Touch();

        var saved = await _unitOfWork.SaveChangesAsync(ct);

        return saved.IsFailure ? Fail(saved) : saved;
    }

    private Result Fail(Result result)
    {
        _logger.LogWarning("Falha ao alterar o bloqueio do produto: {Error}", result.Error);
        return result;
    }
}
