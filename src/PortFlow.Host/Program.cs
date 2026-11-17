using PortFlow.Identity;
using PortFlow.Contract;
using PortFlow.Contract.Api;
using PortFlow.Customer;
using PortFlow.Pricing;
using PortFlow.Pricing.Infrastructure;
using Microsoft.Extensions.DependencyInjection.Extensions;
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
builder.Services.AddPriceListCustomerQueries();
builder.AddPortFlowWorkflow();
builder.Services.AddControllers().AddApplicationPart(typeof(CatalogController).Assembly);
builder.Services.TryAddScoped<IContractServiceCatalog, ContractServiceCatalogAdapter>();
builder.AddPortFlowContract();
builder.AddPortFlowVolume();
builder.AddPortFlowAudit();

var app = builder.Build();
app.UsePortFlowShared();
app.Run();

public partial class Program;