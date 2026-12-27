
using CatalogHub.Api.Http;
using CatalogHub.Application.Common.Pagination;
using CatalogHub.Application.DTOs;
using CatalogHub.Application.DTOs.Products;
using CatalogHub.Application.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;

namespace CatalogHub.Api.Controllers
{
    [ApiController]
    [Route("api/products")]
    [RequestSizeLimit(64 * 1024)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public class ProductController(IProductService service) : ControllerBase
    {
        [HttpGet]
        public async Task<ActionResult<PagedResult<ProductListItem>>> GetProducts([FromQuery] ProductQuery query, CancellationToken cancellationToken)
        {
            var products = await service.GetStorefrontListAsync(query, cancellationToken);
            return Ok(products);
        }

        [HttpGet("by-slug/{slug}")]
        [ProducesETag(StatusCodes.Status200OK)]
        [ProducesResponseType<ProductDetailDto>(StatusCodes.Status200OK)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ProductDetailDto>> GetProduct(string slug, CancellationToken cancellationToken)
        {
            var product = await service.GetStorefrontBySlugAsync(slug, cancellationToken);
            if (product is null) return NotFound();

            return Ok(product);
        }
    }
}
