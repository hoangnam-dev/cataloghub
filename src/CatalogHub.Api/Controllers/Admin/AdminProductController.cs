using CatalogHub.Api.Http;
using CatalogHub.Application.Common.Pagination;
using CatalogHub.Application.DTOs;
using CatalogHub.Application.DTOs.Products;
using CatalogHub.Application.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;

namespace CatalogHub.Api.Controllers.Admin;

[ApiController]
[Route("api/admin/products")]
[RequestSizeLimit(64 * 1024)]
[ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
public sealed class AdminProductController(IProductService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<ProductListItem>>> GetProducts([FromQuery] ProductQuery query, CancellationToken cancellationToken)
    {
        var products = await service.GetListAsync(query, cancellationToken);

        return Ok(products);
    }

    [HttpGet("{id:guid}")]
    [ProducesETag(StatusCodes.Status200OK)]
    [ProducesResponseType<ProductDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProductDto>> GetProduct(Guid id, CancellationToken cancellationToken)
    {
        var product = await service.GetByIdAsync(id, cancellationToken);
        if (product is null) return NotFound();

        Response.Headers.ETag = EntityTag.Format(product.Version);
        return Ok(product);
    }

    [HttpPost]
    [ProducesETag(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status413PayloadTooLarge)]
    public async Task<ActionResult<ProductDto>> CreateProduct([FromBody]ProductCreateDto dto, CancellationToken cancellationToken)
    {
        var product = await service.AddAsync(dto, cancellationToken);
        Response.Headers.ETag = EntityTag.Format(product.Version);

        return CreatedAtAction(nameof(GetProduct), new {id = product.Id}, product);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status412PreconditionFailed)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status413PayloadTooLarge)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status428PreconditionRequired)]
    public async Task<IActionResult> UpdateProduct(Guid id, [FromBody]ProductUpdateDto dto, [FromHeader(Name = EntityTag.IfMatchHeader)]string? ifMatch, CancellationToken cancellationToken)
    {
        var error = this.ValidateIfMatch(ifMatch, out var version);
        if(error is not null)
        {
            return error;
        }

        var result = await service.UpdateAsync(id, dto, version, cancellationToken);

        return this.ToActionResult(result);
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status412PreconditionFailed)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status428PreconditionRequired)]
    public async Task<IActionResult> DeleteProduct(Guid id, [FromHeader(Name = EntityTag.IfMatchHeader)]string? ifMatch, CancellationToken cancellationToken)
    {
        var error = this.ValidateIfMatch(ifMatch, out var version);
        if(error is not null)
        {
            return error;
        }

        var result = await service.DeleteAsync(id, version, cancellationToken);

        return this.ToActionResult(result);
    }
}