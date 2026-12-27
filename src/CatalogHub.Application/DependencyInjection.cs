using CatalogHub.Application.Interfaces.Services;
using CatalogHub.Application.Mappings;
using CatalogHub.Application.Services;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Text;

namespace CatalogHub.Application
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddApplicationDI(this IServiceCollection services)
        {
            services.AddSingleton(TimeProvider.System);
            services.AddAutoMapper(cfg =>
            {
                cfg.AddProfile<ProductProfile>();
                cfg.AddProfile<BrandProfile>();
            });

            services.AddScoped<IProductService, ProductService>();
            services.AddScoped<IBrandService, BrandService>();

            return services;
        }
    }
}
