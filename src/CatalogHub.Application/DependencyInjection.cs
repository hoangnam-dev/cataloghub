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
            services.AddAutoMapper(cfg =>
            {
                cfg.AddProfile<ProductProfile>();
            });

            services.AddScoped<IProductService, ProductService>();

            return services;
        }
    }
}
