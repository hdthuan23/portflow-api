using PortFlow.Identity;
using PortFlow.Contract;
using PortFlow.Contract.Api;
using PortFlow.Customer;
using PortFlow.Customer.Api;
using PortFlow.Pricing;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PortFlow.Shared;
using PortFlow.Shared.Config;
using PortFlow.Workflow;

// Profile = môi trường ASP.NET: api (mặc định) | worker | dev | test (= SPRING_PROFILES_ACTIVE của bản Java).
var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    EnvironmentName = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "api",
});
builder.Configuration.AddLegacyEnvironmentVariables();

builder.AddPortFlowShared();
builder.AddPortFlowIdentity();
builder.AddPortFlowWorkflow();
builder.Services.TryAddScoped<ICustomerQuery, CustomerQueryAdapter>();
builder.Services.AddCustomerHttp();
builder.Services.AddControllers().AddApplicationPart(typeof(CatalogController).Assembly);
builder.Services.TryAddScoped<IContractServiceCatalog, ContractServiceCatalogAdapter>();
builder.AddPortFlowContract();

var app = builder.Build();
app.UsePortFlowShared();
app.Run();

public partial class Program;