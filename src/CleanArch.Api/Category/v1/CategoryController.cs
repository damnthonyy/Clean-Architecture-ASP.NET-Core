using CleanArch.Api.Controllers;
using CleanArch.Api.ExceptionHandling;
using CleanArch.Application.UseCases.Categories.CreateCategory;
using CleanArch.Application.UseCases.Categories.GetCategoriesList;
using CleanArch.Application.UseCases.Categories.GetCategoriesListWithEvents;
using Microsoft.AspNetCore.Mvc;

namespace CleanArch.Api.Category.v1;

public class CategoryController : BaseController
{
    [HttpGet("all", Name = "GetAllCategories")]
    [ProducesResponseType<GetCategoriesListResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAllCategories([FromServices] GetCategoriesListHandler handler, CancellationToken cancellationToken) =>
        Ok(await handler.HandleAsync(cancellationToken));

    [HttpGet("allwithevents", Name = "GetCategoriesWithEvents")]
    [ProducesResponseType<GetCategoriesListWithEventsResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCategoriesWithEvents(
        bool includeHistory, [FromServices] GetCategoriesListWithEventsHandler handler, CancellationToken cancellationToken) =>
        Ok(await handler.HandleAsync(new GetCategoriesListWithEventsQuery { IncludeHistory = includeHistory }, cancellationToken));

    /// <summary>Returns the new category's id.</summary>
    [HttpPost(Name = "AddCategory")]
    [ProducesResponseType<Guid>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(
        [FromBody] CreateCategoryCommand command, [FromServices] CreateCategoryHandler handler, CancellationToken cancellationToken) =>
        (await handler.HandleAsync(command, cancellationToken)).ToActionResult();
}
