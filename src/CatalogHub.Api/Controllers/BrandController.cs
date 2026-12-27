using CatalogHub.Api.Http;
using CatalogHub.Application.Common.Pagination;
using CatalogHub.Application.DTOs.Brands;
using CatalogHub.Application.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;

namespace CatalogHub.Api.Controllers;

[ApiController]
[Route("api/brands")]
[RequestSizeLimit(64 * 1024)]
[ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
public sealed class BrandController(IBrandService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<BrandListItem>>> GetBrands([FromQuery] BrandListQuery query, CancellationToken cancellationToken)
    {
        var brands = await service.GetStorefrontListAsync(query, cancellationToken);

        return Ok(brands);
    }

    [HttpGet("{slug}")]
    [ProducesETag(StatusCodes.Status200OK)]
    [ProducesResponseType<BrandDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BrandDto>> GetBrand(string slug, CancellationToken cancellationToken)
    {
        var brand = await service.GetStorefrontBySlugAsync(slug, cancellationToken);
        if (brand is null) return NotFound();

        return Ok(brand);
    }
}
