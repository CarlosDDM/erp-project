using MediatR;
using Erp.Api.Common.Controllers;

namespace Erp.Pdv.Api.Controllers;

/// <summary>A entrada do PDV.</summary>
public sealed class EntryController(IMediator mediator) : EntryControllerBase(mediator);
