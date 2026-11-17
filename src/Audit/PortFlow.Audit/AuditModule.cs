using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using PortFlow.Shared.Persistence;

namespace PortFlow.Audit;
public static class AuditModule
{
    public static WebApplicationBuilder AddPortFlowAudit(this WebApplicationBuilder builder)
    {
        builder.Services.AddPortFlowDbContext<AuditDbContext>(includeModuleInterceptors: false);
        builder.Services.AddScoped<AuditAppender>();
        builder.Services.AddScoped<IAuditAppender>(sp => sp.GetRequiredService<AuditAppender>());
        builder.Services.AddScoped<AuditQueryService>();
        builder.Services.AddScoped<AuditSaveChangesInterceptor>();
        builder.Services.AddScoped<ISaveChangesInterceptor>(sp => sp.GetRequiredService<AuditSaveChangesInterceptor>());
        builder.Services.AddScoped<AuthorizationDenialRecorder>();
        builder.Services.AddScoped<PortFlow.Identity.Api.IAuthorizationDenialRecorder>(sp => sp.GetRequiredService<AuthorizationDenialRecorder>());
        return builder;
    }
}
