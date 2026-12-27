using AutoMapper;
using CatalogHub.Application.DTOs.Brands;
using CatalogHub.Domain.Entities;

namespace CatalogHub.Application.Mappings;

public sealed class BrandProfile : Profile
{
    public BrandProfile()
    {
        CreateMap<Brand, BrandDto>();
    }
}
