using PortFlow.Notification;
using PortFlow.Notification.Realtime;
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
using PortFlow.ESign;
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
// Enable after the owning document modules register their signing handlers/renderers.
var esignEnabled = builder.Configuration.GetValue<bool>("Portflow:ESign:Enabled");
if (esignEnabled) builder.AddPortFlowESign();

var app = builder.Build();
app.UsePortFlowShared();
if (esignEnabled) app.UseRateLimiter();
var serveApi = builder.Configuration.GetValue("Portflow:Api:Enabled", true);
builder.Services.AddPortFlowNotifications(serveApi);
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
if (serveApi) app.MapHub<NotificationHub>(NotificationHub.Path, options => options.CloseOnAuthenticationExpiration = true);
app.Run();

public partial class Program;
