# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project intent

Resource management app built on Microsoft Agent Framework (.NET 11, ASP.NET Core). Two domains:
- **Employee agent**: handles employee data, including resume/CV handling and salary-raise requests.
- **Job agent**: handles job vacancies, including finding employees that fit a proposed job description.

Agents are combined into **workflows** to process salary-raise requests and to match employees to job descriptions. The current code is an early scaffold: agents are named `TriageAgent`, `ResumeAgent`, `VacancyAgent` with placeholder instructions, and `ResumeTools` / `ResumeResponse` are empty stubs. Domain names above are the target; the scaffold does not implement them yet.

## Commands

Run from the repository root (`d:\AI\ResourceManager`); the solution is `ResourceManager.slnx`, which contains one project.

- Build: `dotnet build ResourceManager.slnx`
- Run (HTTP profile, port 5269): `dotnet run --project ResourceManager/ResourceManager.csproj --launch-profile http`
- Run with HTTPS and DevUI in the browser: `dotnet run --project ResourceManager/ResourceManager.csproj --launch-profile https` (ports 7274/5269)
- DevUI is mapped only when `ASPNETCORE_ENVIRONMENT=Development` (set by the launch profiles).
- Manual HTTP requests: `ResourceManager/ResourceManager.http`.

There is no test project and no lint/format configuration in the repo yet. Do not invent test or lint commands; if you add a test project, document its single-test command here.

## Configuration

Required settings (read in `Infrastructure/ConfigOptions.cs`):
- `AZURE_OPEN_AI_KEY`: API key. Provide as an environment variable or user secret (`UserSecretsId` is set in the csproj). Never put it in `appsettings*.json`.
- `AzureOpenAI:Endpoint`, `AzureOpenAI:DeploymentModel`, `AzureOpenAI:EmbeddingModel`, `AzureOpenAI:TenantId`: in `appsettings.Development.json`.

Config is assembled in `Program.cs` from `appsettings.json`, `appsettings.{Environment}.json`, and environment variables (later sources override earlier ones).

## Architecture (big picture)

Startup is a single `Program.cs` that calls three registration extensions in order. Understanding them requires reading all three:

1. **`Infrastructure/AgentRegistrationExtension.cs`**
   - `RegisterChatClient` creates an `OpenAIClient` pointed at the Azure OpenAI endpoint, wraps the deployment as an `IChatClient`, and registers it as a singleton. All agents share this single `IChatClient`.
   - `RegisterAgents` registers named agents with `builder.AddAIAgent(name, factory)`. Each is a `ChatClientAgent` with its own instructions and description. Agents are resolved by name via keyed services (`GetRequiredKeyedService<AIAgent>("...")`).

2. **`Infrastructure/WorkflowRegistrationExtension.cs`**
   - Builds workflows from the registered agents, using `builder.AddWorkflow(...).AddAsAIAgent()`, so each workflow is also exposed as an agent.
   - `Workflow_Sequential`: `AgentWorkflowBuilder.BuildSequential` runs agents in order.
   - `Workflow_GroupChat`: round-robin group chat, capped at `MaximumIterationCount = 3`.
   - Adding a workflow means adding another `AddWorkflow` block here; the agents it uses must already be registered in step 1.

3. **HTTP surface in `Program.cs`**: `AddOpenAIResponses` / `AddOpenAIConversations` with `MapOpenAIResponses` / `MapOpenAIConversations` expose agents and workflows through OpenAI-compatible endpoints. `AddDevUI` / `MapDevUI` add a browser UI in Development only.

Tools for agents live under `AgentTools/` (e.g. `AgentTools/Resume/`). They are not yet wired into any agent: the `tools:` argument is `null` in every agent registration. Wiring a tool means passing it in that argument.
