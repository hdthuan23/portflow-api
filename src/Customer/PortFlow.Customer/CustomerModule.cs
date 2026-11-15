using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using PortFlow.Customer.Api;
using PortFlow.Customer.Application;
using PortFlow.Customer.Infrastructure;
using PortFlow.Identity.Api;
using PortFlow.Shared.Persistence;

namespace PortFlow.Customer;

public static class CustomerModule
{
    public static WebApplicationBuilder AddPortFlowCustomer(this WebApplicationBuilder builder)
    {
        var services = builder.Services;
        services.AddPortFlowDbContext<CustomerDbContext>();
        services.AddSingleton<IConstraintErrorMapping, CustomerConstraintMapping>();
        services.AddScoped<CustomerReadRepository>();
        services.AddScoped<CustomerCodeGenerator>();
        services.AddScoped<CustomerHistory>();
        services.AddScoped<ICustomerAccess, CustomerAccess>();
        services.AddScoped<CustomerService>();
        services.AddScoped<CustomerQueryService>();
        services.AddScoped<ICustomerQuery>(sp => sp.GetRequiredService<CustomerQueryService>());
        services.AddScoped<IScopeResolver>(sp => sp.GetRequiredService<CustomerQueryService>());
        services.AddScoped<CustomerOverviewQuery>();
        services.AddOptions<CustomerOverviewOptions>().BindConfiguration("Portflow:Customer:Overview")
            .Validate(o => o.BranchTimeout > TimeSpan.Zero && o.BranchTimeout <= TimeSpan.FromSeconds(30),
                "Customer overview timeout must be between 0 and 30 seconds").ValidateOnStart();
        services.AddControllers().AddApplicationPart(typeof(CustomerModule).Assembly);
        return builder;
    }
}
