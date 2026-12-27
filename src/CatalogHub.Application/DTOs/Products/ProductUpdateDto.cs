using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using CatalogHub.Domain.Enums;

namespace CatalogHub.Application.DTOs.Products;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]

public class ProductUpdateDto : ProductWriteDto
{
    [EnumDataType(typeof(ProductStatus))]
    [JsonConverter(typeof(JsonStringEnumConverter<ProductStatus>))]
    public required ProductStatus Status { get; init; }
}
