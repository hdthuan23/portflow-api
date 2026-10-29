using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using PortFlow.Shared.Persistence;

namespace PortFlow.Volume;

public static class VolumeModule
{
    public static WebApplicationBuilder AddPortFlowVolume(this WebApplicationBuilder builder)
    {
        builder.Services.AddPortFlowDbContext<VolumeDbContext>();
        builder.Services.AddScoped<VolumeService>();
        builder.Services.AddScoped<IVolumePeriodGuard>(sp => sp.GetRequiredService<VolumeService>());
        builder.Services.AddSingleton<IServiceCatalogQuery, DevServiceCatalogQuery>();
        return builder;
    }
}
