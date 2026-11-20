using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using PortFlow.Shared.Domain;
using PortFlow.Shared.Persistence;

namespace PortFlow.Billing;

public static class BillingModule
{
    public static WebApplicationBuilder AddPortFlowBilling(this WebApplicationBuilder builder)
    {
        builder.Services.AddScoped<BillingStore>();
        builder.Services.AddScoped<BillingService>();
        builder.Services.AddSingleton<IConstraintErrorMapping, BillingConstraintMapping>();
        builder.Services.AddControllers().AddApplicationPart(typeof(BillingModule).Assembly);
        return builder;
    }
}

internal sealed class BillingConstraintMapping : IConstraintErrorMapping
{
    public IReadOnlyDictionary<string, IErrorCode> Mappings { get; } = new Dictionary<string, IErrorCode>
    {
        ["uq_billing_original_period"] = BillingError.InvalidInput,
        ["uq_billing_line_no"] = BillingError.InvalidInput,
        ["payment_sheet_number_key"] = BillingError.InvalidInput,
        ["ck_billing_amount"] = BillingError.NegativeTotal,
        ["ck_billing_line_amount"] = BillingError.InvalidInput
    };
}
