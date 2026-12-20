using CleanArch.Api.ExceptionHandling;
using CleanArch.Api.Extensions;
using CleanArch.Application.UseCases.Categories.CreateCategory;
using CleanArch.Application.UseCases.Categories.DeleteCategory;
using CleanArch.Application.UseCases.Categories.GetCategoriesList;
using CleanArch.Application.UseCases.Categories.GetCategoriesListWithEvents;
using CleanArch.Application.UseCases.Categories.UpdateCategory;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CleanArch.Api.Controllers;

public class CategoriesController : BaseController
{
    [Authorize(Policy = Policies.CanRead)]
    [HttpGet("all", Name = "GetAllCategories")]
    [ProducesResponseType<GetCategoriesListResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAllCategories([FromServices] GetCategoriesListHandler handler, CancellationToken cancellationToken) =>
        Ok(await handler.HandleAsync(cancellationToken));

    [Authorize(Policy = Policies.CanRead)]
    [HttpGet("allwithevents", Name = "GetCategoriesWithEvents")]
    [ProducesResponseType<GetCategoriesListWithEventsResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCategoriesWithEvents(
        bool includeHistory, [FromServices] GetCategoriesListWithEventsHandler handler, CancellationToken cancellationToken) =>
        Ok(await handler.HandleAsync(new GetCategoriesListWithEventsQuery { IncludeHistory = includeHistory }, cancellationToken));

    /// <summary>Returns the new category's id.</summary>
    [Authorize(Policy = Policies.CanWrite)]
    [HttpPost(Name = "AddCategory")]
    [ProducesResponseType<Guid>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(
        [FromBody] CreateCategoryCommand command, [FromServices] CreateCategoryHandler handler, CancellationToken cancellationToken) =>
        (await handler.HandleAsync(command, cancellationToken)).ToActionResult();

    [Authorize(Policy = Policies.CanWrite)]
    [HttpPut(Name = "UpdateCategory")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(
        [FromBody] UpdateCategoryCommand command, [FromServices] UpdateCategoryHandler handler, CancellationToken cancellationToken) =>
        (await handler.HandleAsync(command, cancellationToken)).ToActionResult();

    /// <summary>Deletes the category and all its events.</summary>
    [Authorize(Policy = Policies.CanWrite)]
    [HttpDelete("{id:guid}", Name = "DeleteCategory")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, [FromServices] DeleteCategoryHandler handler, CancellationToken cancellationToken) =>
        (await handler.HandleAsync(id, cancellationToken)).ToActionResult();
}
