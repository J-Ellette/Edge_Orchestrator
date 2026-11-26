# Edge_Orchestrator
The app keeps a Windows PC healthy with almost no AI running most of the time. Cheap statistical watchers run all the time. A local LLM wakes only to explain, decide edge cases, or chat. Every OS change goes through a fixed list of actions that a privileged service carries out after a deterministic policy check.

## Build

Requirements:
- Windows 10/11
- .NET 8 SDK
- Administrator access to install and run the service

Open `EdgeOrchestrator.slnx` or build from PowerShell:

```powershell
dotnet build EdgeOrchestrator.slnx
```

Run unit tests:

```powershell
dotnet test EdgeOrchestrator.slnx
```

The current implementation establishes the service, SQLite audit store, fixed action catalog, policy engine, named pipe IPC, and WPF tray shell. Watcher and manager integrations are added incrementally by the Build Sheet.
