using PortFlow.Billing;
using PortFlow.Contract;
using PortFlow.Customer;
using PortFlow.Identity;
using PortFlow.Customer;
using PortFlow.Contract.Infrastructure;
using PortFlow.Pricing.Infrastructure;
using PortFlow.Pricing;
using PortFlow.Shared;
using PortFlow.Shared.Config;
using PortFlow.Workflow;
using PortFlow.Volume;
using PortFlow.Audit;

// Profile = môi trường ASP.NET: api (mặc định) | worker | dev | test (= SPRING_PROFILES_ACTIVE của bản Java).
var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    EnvironmentName = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "api",
});
builder.Configuration.AddLegacyEnvironmentVariables();

builder.AddPortFlowShared();
builder.AddPortFlowIdentity();
builder.AddPortFlowCustomer();
builder.Services.AddContractCustomerQueries();
builder.Services.AddPriceListCustomerQueries();
builder.AddPortFlowWorkflow();
builder.AddPortFlowBilling();
builder.AddPortFlowCustomer();
builder.AddPortFlowWorkflow();
builder.AddPortFlowContract();
builder.AddPortFlowPricing();
builder.AddPortFlowBilling();
builder.AddPortFlowVolume();
builder.AddPortFlowAudit();

var app = builder.Build();
app.UsePortFlowShared();
app.Run();

public partial class Program;
