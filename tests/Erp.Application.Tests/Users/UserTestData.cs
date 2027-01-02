using NSubstitute;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Interfaces;
using Erp.Domain.ReadModels;

namespace Erp.Application.Tests.Users;

internal static class UserTestData
{
    public const string Senha = "senha-secreta";

    public static User Usuario(int id = 1, params int[] companyIds)
    {
        var user = User.Create("Carlos", "carlos", "hash").Value!;
        typeof(User).GetProperty(nameof(User.Id))!.SetValue(user, id);

        foreach (var companyId in companyIds.Length == 0 ? [1] : companyIds)
            user.AddCompany(companyId, 1);

        return user;
    }

    public static Role Perfil() => Role.Create("Caixa").Value!;

    public static IUnitOfWork UnitOfWork()
    {
        var unitOfWork = Substitute.For<IUnitOfWork>();
        unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(Result.Ok());
        return unitOfWork;
    }

    public static IUserRepository Repository(User? user = null)
    {
        var repository = Substitute.For<IUserRepository>();
        repository.ListLinksAsync(Arg.Any<IReadOnlyCollection<int>>(), Arg.Any<CancellationToken>())
            .Returns([new UserCompanyLink(1, 1, "Matriz", 1, "Caixa")]);

        if (user is not null)
        {
            repository.FirstOrDefaultAsync(user.Id, Arg.Any<CancellationToken>()).Returns(user);
            repository.FindForUpdateAsync(user.Id, Arg.Any<CancellationToken>()).Returns(user);
        }

        return repository;
    }

    public static void FalharAoSalvar(IUnitOfWork unitOfWork)
        => unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>())
            .Returns(Result.Fail("Conflito.", ErrorType.Conflict));
}
