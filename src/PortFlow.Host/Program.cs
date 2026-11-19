using PortFlow.Identity;
using PortFlow.Shared;
using PortFlow.Shared.Config;
using PortFlow.Workflow;
using PortFlow.ESign;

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
// Enable after the owning document modules register their signing handlers/renderers.
var esignEnabled = builder.Configuration.GetValue<bool>("Portflow:ESign:Enabled");
if (esignEnabled) builder.AddPortFlowESign();

var app = builder.Build();
app.UsePortFlowShared();
if (esignEnabled) app.UseRateLimiter();
app.Run();

public partial class Program;
