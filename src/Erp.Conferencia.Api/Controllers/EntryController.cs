using MediatR;
using Erp.Api.Common.Controllers;

namespace Erp.Conferencia.Api.Controllers;

/// <summary>A entrada da Conferência.</summary>
public sealed class EntryController(IMediator mediator) : EntryControllerBase(mediator);
