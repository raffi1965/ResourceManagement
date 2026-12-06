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