using CleanArch.Api.ExceptionHandling;
using CleanArch.Api.Extensions;
using CleanArch.Api.Swagger;
using CleanArch.Application.UseCases.Events.CreateEvent;
using CleanArch.Application.UseCases.Events.DeleteEvent;
using CleanArch.Application.UseCases.Events.GetEventDetail;
using CleanArch.Application.UseCases.Events.GetEventsExport;
using CleanArch.Application.UseCases.Events.GetEventsList;
using CleanArch.Application.UseCases.Events.UpdateEvent;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CleanArch.Api.Controllers;

public class EventsController : BaseController
{
    [Authorize(Policy = Policies.CanRead)]
    [HttpGet(Name = "GetAllEvents")]
    [ProducesResponseType<GetEventsListResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll([FromServices] GetEventsListHandler handler, CancellationToken cancellationToken) =>
        Ok(await handler.HandleAsync(cancellationToken));

    [Authorize(Policy = Policies.CanRead)]
    [HttpGet("{id:guid}", Name = "GetEventById")]
    [ProducesResponseType<GetEventDetailResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetEventById(Guid id, [FromServices] GetEventDetailHandler handler, CancellationToken cancellationToken) =>
        (await handler.HandleAsync(id, cancellationToken)).ToActionResult();

    /// <summary>Returns the new event's id.</summary>
    [Authorize(Policy = Policies.CanWrite)]
    [HttpPost(Name = "AddEvent")]
    [ProducesResponseType<Guid>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(
        [FromBody] CreateEventCommand command, [FromServices] CreateEventHandler handler, CancellationToken cancellationToken) =>
        (await handler.HandleAsync(command, cancellationToken)).ToActionResult();

    [Authorize(Policy = Policies.CanWrite)]
    [HttpPut(Name = "UpdateEvent")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(
        [FromBody] UpdateEventCommand command, [FromServices] UpdateEventHandler handler, CancellationToken cancellationToken) =>
        (await handler.HandleAsync(command, cancellationToken)).ToActionResult();

    [Authorize(Policy = Policies.CanWrite)]
    [HttpDelete("{id:guid}", Name = "DeleteEvent")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, [FromServices] DeleteEventHandler handler, CancellationToken cancellationToken) =>
        (await handler.HandleAsync(id, cancellationToken)).ToActionResult();

    [Authorize(Policy = Policies.CanRead)]
    [HttpGet("export", Name = "ExportEvents")]
    [FileResultContentType("text/csv")]
    public async Task<FileResult> ExportEvents([FromServices] GetEventsExportHandler handler, CancellationToken cancellationToken)
    {
        var export = await handler.HandleAsync(cancellationToken);
        return File(export.Data, export.ContentType, export.FileName);
    }
}
