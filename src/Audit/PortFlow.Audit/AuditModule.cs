using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using PortFlow.Shared.Persistence;

namespace PortFlow.Audit;
public static class AuditModule
{
    public static WebApplicationBuilder AddPortFlowAudit(this WebApplicationBuilder builder)
    {
        builder.Services.AddPortFlowDbContext<AuditDbContext>();
        builder.Services.AddScoped<AuditAppender>();
        builder.Services.AddScoped<IAuditAppender>(sp => sp.GetRequiredService<AuditAppender>());
        builder.Services.AddScoped<AuditQueryService>();
        return builder;
    }
}
