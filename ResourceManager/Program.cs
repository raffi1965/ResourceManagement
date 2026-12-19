using System.Diagnostics;
using Microsoft.Agents.AI.DevUI;
using Microsoft.Agents.AI.Hosting.AGUI.AspNetCore;
using Microsoft.Extensions.AI;
using ResourceManager.Endpoints;
using ResourceManager.Extensions;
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
RegistrationExtension.RegisterTools(builder, builder.Services, configuration);

WorkflowSalaryApprovalExtension.BuildWorkflow(builder, builder.Services, configuration);

WorkflowDepartmentExtension.BuildWorkflow(builder, builder.Services, configuration);


//WorkflowTriageHrAndTech.BuildWorkflow(builder, builder.Services, configuration);
//WorkflowRootDispetcher.BuildWorkflow(builder, builder.Services, configuration);

builder.Services.AddDevUI();
builder.Services.AddOpenAIResponses();
builder.Services.AddOpenAIConversations();
builder.Services.AddOpenApi();

builder.Services.AddAGUIServer();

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

app.Run("https://localhost:7274/");
