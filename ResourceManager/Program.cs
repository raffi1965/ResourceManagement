using System.Diagnostics;
using Microsoft.Agents.AI.DevUI;
using ResourceManager.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

var activitySource = new ActivitySource("ResourceManagementActivitySource");

var configuration = builder.Configuration
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
    .AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json", optional: true, reloadOnChange: true)
    .AddEnvironmentVariables()
    .Build();

builder.Services.AddSingleton(configuration);

AgentRegistrationExtension.RegisterChatClient(builder, builder.Services, configuration);
AgentRegistrationExtension.RegisterAgents(builder, builder.Services, configuration);
ToolsRegistrationExtension.RegisterTools(builder, builder.Services, configuration);
WorkflowRegistrationExtension.BuildWorkflow(builder, builder.Services, configuration);

builder.Services.AddDevUI();
builder.Services.AddOpenAIResponses();
builder.Services.AddOpenAIConversations();

var app = builder.Build();

app.MapOpenAIResponses();
app.MapOpenAIConversations();

if (app.Environment.IsDevelopment())
{
    app.MapDevUI();
}

app.Run();
