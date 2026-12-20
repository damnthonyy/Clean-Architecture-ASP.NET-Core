using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CleanArch.Api.Controllers;

/// <summary>
/// Shared attributes of the versioned controllers. Every action requires a signed-in user unless it says
/// otherwise; actions narrow it down with <see cref="Extensions.Policies"/>.
/// </summary>
[Authorize]
[ApiController]
[Route("api/v{version:apiVersion}/[controller]")]
[ApiVersion("1.0")]
public abstract class BaseController : ControllerBase;
