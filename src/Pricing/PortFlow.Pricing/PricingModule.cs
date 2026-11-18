using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

using PortFlow.Pricing.Api;
using PortFlow.Pricing.Application;
using PortFlow.Pricing.Infrastructure;
using PortFlow.Pricing.Web;
using PortFlow.Shared.Persistence;

namespace PortFlow.Pricing;

public static class PricingModule
{
    public static WebApplicationBuilder AddPortFlowPricing(this WebApplicationBuilder builder)
    {
        builder.Services.AddSingleton<IConstraintErrorMapping, PricingConstraintErrorMapping>();
        builder.Services.AddScoped<PricingStore>();
        builder.Services.AddScoped<CatalogService>();
        builder.Services.AddScoped<PriceListService>();
        builder.Services.AddScoped<IServiceCatalogQuery>(sp => sp.GetRequiredService<CatalogService>());
        builder.Services.AddControllers().AddApplicationPart(typeof(CatalogController).Assembly);
        return builder;
    }
}
