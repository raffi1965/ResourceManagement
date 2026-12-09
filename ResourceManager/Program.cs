using System.Diagnostics;
using Microsoft.Agents.AI.DevUI;
using ResourceManager.Endpoints;
using ResourceManager.Infrastructure;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

var activitySource = new ActivitySource("ResourceManagementActivitySource");

var configuration = builder.Configuration
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
    .AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json", optional: true, reloadOnChange: true)
    .AddEnvironmentVariables()
    .Build();

builder.Services.AddSingleton(configuration);
builder.Services.AddProblemDetails();

AgentRegistrationExtension.RegisterChatClient(builder, builder.Services, configuration);
AgentRegistrationExtension.RegisterAgents(builder, builder.Services, configuration);
ToolsRegistrationExtension.RegisterTools(builder, builder.Services, configuration);
WorkflowRegistrationExtension.BuildWorkflow(builder, builder.Services, configuration);

builder.Services.AddDevUI();
builder.Services.AddOpenAIResponses();
builder.Services.AddOpenAIConversations();
builder.Services.AddOpenApi();

var app = builder.Build();

app.MapOpenAIResponses();
app.MapOpenAIConversations();
app.MapChatEndpoints();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapDevUI();
    app.MapScalarApiReference();
}

app.Run();
