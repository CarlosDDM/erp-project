using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Erp.Application.Commands.Categories.CreateCategory;
using Erp.Application.Commands.Categories.DeleteCategory;
using Erp.Application.Commands.Categories.UpdateCategory;
using Erp.Application.Commands.Products.SetProductCategory;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Domain.Interfaces;

namespace Erp.Application.Tests.Categories;

public sealed class CategoryHandlersTests
{
    private readonly ICategoryRepository _repository = Substitute.For<ICategoryRepository>();
    private readonly IProductRepository _products = Substitute.For<IProductRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly Category _departamento = Category.Create("Mercearia").Value!;

    public CategoryHandlersTests()
    {
        _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(Result.Ok());
        _repository.FirstOrDefaultAsync(1, Arg.Any<CancellationToken>()).Returns(_departamento);
        _repository.FindForUpdateAsync(1, Arg.Any<CancellationToken>()).Returns(_departamento);
    }

    private Task<Result<CategoryResponse>> Criar(int? parentCategoryId)
        => new CreateCategoryHandler(_repository, _unitOfWork, NullLogger<CreateCategoryHandler>.Instance)
            .Handle(new CreateCategoryCommand("Bebidas", parentCategoryId), default);

    private Task<Result> Excluir(int id)
        => new DeleteCategoryHandler(_repository, _unitOfWork, NullLogger<DeleteCategoryHandler>.Instance)
            .Handle(new DeleteCategoryCommand(id), default);

    private Task<Result> Classificar(int productId, int? categoryId)
        => new SetProductCategoryHandler(_products, _repository, _unitOfWork, NullLogger<SetProductCategoryHandler>.Instance)
            .Handle(new SetProductCategoryCommand(productId, categoryId), default);

    [Fact]
    public async Task Create_DentroDeDepartamento_DeveCriarSecao()
    {
        var result = await Criar(1);

        Assert.Equal(CategoryLevel.Section, result.Value!.Level);
        _repository.Received(1).Add(Arg.Any<Category>());
    }

    [Fact]
    public async Task Create_PaiInexistente_DeveRetornarNotFound()
        => Assert.Equal(ErrorType.NotFound, (await Criar(9)).ErrorType);

    [Fact]
    public async Task Create_NomeRepetido_DeveRetornarConflictSemGravar()
    {
        _repository.NameExistsAsync("Bebidas", null, null, Arg.Any<CancellationToken>()).Returns(true);

        Assert.Equal(ErrorType.Conflict, (await Criar(null)).ErrorType);
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Update_Inexistente_DeveRetornarNotFound()
    {
        var handler = new UpdateCategoryHandler(_repository, _unitOfWork, NullLogger<UpdateCategoryHandler>.Instance);

        Assert.Equal(ErrorType.NotFound, (await handler.Handle(new UpdateCategoryCommand(9, "X", null), default)).ErrorType);
    }

    [Fact]
    public async Task Delete_EmUso_DeveRetornarConflictSemExcluir()
    {
        _repository.IsInUseAsync(1, Arg.Any<CancellationToken>()).Returns(true);

        Assert.Equal(ErrorType.Conflict, (await Excluir(1)).ErrorType);
        _repository.DidNotReceive().Remove(Arg.Any<Category>());
    }

    [Fact]
    public async Task Delete_SemUso_DeveExcluir()
    {
        Assert.True((await Excluir(1)).IsSuccess);
        _repository.Received(1).Remove(_departamento);
    }

    [Fact]
    public async Task SetProductCategory_DeveValidarProdutoECategoria()
    {
        _products.FindForUpdateAsync(5, Arg.Any<CancellationToken>()).Returns(Product.Create("Cola", ProductType.Unit).Value!);

        Assert.Equal(ErrorType.NotFound, (await Classificar(6, 1)).ErrorType);
        Assert.Equal(ErrorType.NotFound, (await Classificar(5, 9)).ErrorType);
        Assert.True((await Classificar(5, 1)).IsSuccess);
        Assert.True((await Classificar(5, null)).IsSuccess);
    }

    [Fact]
    public void Tree_DeveAninharDepartamentos()
    {
        var node = Assert.Single(CategoryTreeResponse.Build([_departamento]));

        Assert.Equal("Mercearia", node.Name);
        Assert.Empty(node.Children);
    }
}
