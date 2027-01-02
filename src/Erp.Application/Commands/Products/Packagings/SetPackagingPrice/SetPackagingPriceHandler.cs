using MediatR;
using Erp.Domain.Common;
using Erp.Domain.Interfaces;

namespace Erp.Application.Commands.Products.Packagings.SetPackagingPrice;

public sealed class SetPackagingPriceHandler(IProductRepository products, IProductPackagingRepository packagings,
    ICompanyRepository companies, IUnitOfWork unitOfWork) : IRequestHandler<SetPackagingPriceCommand, Result>
{
    public async Task<Result> Handle(SetPackagingPriceCommand command, CancellationToken ct)
    {
        var product = await products.FindProductAsync(command.ProductId, ct);

        if (product.IsFailure)
            return Result.Fail(product.Error, product.ErrorType);

        if (await packagings.FindForUpdateAsync(command.ProductId, command.Id, ct) is null)
            return PackagingRules.NotFound();

        var price = await companies.BuildPriceAsync(command.Id, command.Price, command.CompanyId, ct);

        if (price.IsFailure)
            return Result.Fail(price.Error, price.ErrorType);

        packagings.Add(price.Value!);
        product.Value!.Touch();
        return await unitOfWork.SaveChangesAsync(ct);
    }
}
