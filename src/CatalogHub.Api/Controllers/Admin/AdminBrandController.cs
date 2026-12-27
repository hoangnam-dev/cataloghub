using CatalogHub.Api.Http;
using CatalogHub.Application.Common.Pagination;
using CatalogHub.Application.Common.Results;
using CatalogHub.Application.DTOs.Brands;
using CatalogHub.Application.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;

namespace CatalogHub.Api.Controllers.Admin;

[ApiController]
[Route("api/admin/brands")]
[RequestSizeLimit(64 * 1024)]
[ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
public sealed class AdminBrandController(IBrandService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<BrandListItem>>> GetBrands([FromQuery] BrandListQuery query, CancellationToken cancellationToken)
    {
        var brands = await service.GetListAsync(query, cancellationToken);

        return Ok(brands);
    }

    [HttpGet("{id:guid}")]
    [ProducesETag(StatusCodes.Status200OK)]
    [ProducesResponseType<BrandDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BrandDto>> GetBrand(Guid id, CancellationToken cancellationToken)
    {
        var brand = await service.GetByIdAsync(id, cancellationToken);
        if (brand is null) return NotFound();

        Response.Headers.ETag = EntityTag.Format(brand.Version);

        return Ok(brand);
    }

    [HttpPost]
    [ProducesResponseType<BrandDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status413PayloadTooLarge)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<BrandDto>> CreateBrand([FromBody] BrandWriteDto dto, CancellationToken cancellationToken)
    {
        var brand = await service.AddAsync(dto, cancellationToken);
        Response.Headers.ETag = EntityTag.Format(brand.Version);
        return CreatedAtAction(nameof(GetBrand), new { id = brand.Id }, brand);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status412PreconditionFailed)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status413PayloadTooLarge)]
    public async Task<IActionResult> UpdateBrand(Guid id, [FromBody] BrandWriteDto dto, [FromHeader(Name = EntityTag.IfMatchHeader)] string? ifMatch, CancellationToken cancellationToken)
    {
        var error = this.ValidateIfMatch(ifMatch, out var version);
        if (error is not null)
        {
            return error;
        }
        var result = await service.UpdateAsync(id, dto, version, cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteBrand(Guid id, [FromHeader(Name = EntityTag.IfMatchHeader)] string? ifMatch, CancellationToken cancellationToken)
    {
        var error = this.ValidateIfMatch(ifMatch, out var version);
        if (error is not null)
        {
            return error;
        }

        var result = await service.DeleteAsync(id, version, cancellationToken);

        return this.ToActionResult(result);
    }
}