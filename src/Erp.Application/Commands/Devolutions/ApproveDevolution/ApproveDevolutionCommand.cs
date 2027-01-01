using MediatR;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Enums;

namespace Erp.Application.Commands.Devolutions.ApproveDevolution;

/// <summary>RefundMethod é obrigatório quando os itens aprovados agora têm valor a reembolsar.</summary>
public sealed record ApproveDevolutionCommand(int Id, int UserId, List<int>? ItemIds = null,
    OrderPaymentMethod? RefundMethod = null)
    : IRequest<Result<DevolutionResponse>>;
