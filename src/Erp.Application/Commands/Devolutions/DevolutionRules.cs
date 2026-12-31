using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Interfaces;

namespace Erp.Application.Commands.Devolutions;

internal static class DevolutionRules
{
    public static Result DevolutionNotFound(int id) => Result.Fail($"Devolução {id} não encontrada.", ErrorType.NotFound);

    /// <summary>Relê a devolução já gravada, com nomes de empresa, usuário e produtos.</summary>
    public static async Task<Result<DevolutionResponse>> ReadResponseAsync(
        this IDevolutionRepository repository, int devolutionId, CancellationToken ct)
    {
        var detail = await repository.FindDetailAsync(devolutionId, ct);

        return detail is null
            ? Result<DevolutionResponse>.Fail($"Devolução {devolutionId} não encontrada.", ErrorType.NotFound)
            : Result<DevolutionResponse>.Ok(DevolutionResponse.From(detail));
    }
}
