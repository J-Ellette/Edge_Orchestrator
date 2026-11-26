using System.Diagnostics;
using System.Text.Json;

namespace EdgeOrchestrator.Service;

public sealed class Worker(
    ILogger<Worker> logger,
    AuditStore store,
    PolicyEngine policy,
    NamedPipeServer pipe) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        store.Initialize();
        pipe.Start(stoppingToken);
        logger.LogInformation("Edge Orchestrator service started");

        while (!stoppingToken.IsCancellationRequested)
        {
            await SampleProcessesAsync();
            await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
        }
    }

    private async Task SampleProcessesAsync()
    {
        await Task.CompletedTask;
        foreach (var process in Process.GetProcesses())
        {
            try
            {
                if (process.PrivateMemorySize64 <= 1024L * 1024 * 1024)
                    continue;

                var image = process.MainModule?.FileName ?? process.ProcessName;
                var request = new Contracts.ActionRequest
                {
                    Id = $"a_{Guid.NewGuid():N}"[..12],
                    Source = "watcher",
                    Action = "set_priority",
                    Params = new Dictionary<string, object?>
                    {
                        ["pid"] = process.Id,
                        ["start_time"] = process.StartTime.ToUniversalTime().ToString("O"),
                        ["level"] = "below_normal"
                    },
                    Reason = $"Process is using {process.PrivateMemorySize64 / 1024 / 1024} MB"
                };

                if (request.Action == "set_priority")
                {
                    // Memory-pressure findings are published, but execution is still policy-gated.
                    policy.Evaluate(request);
                }
            }
            catch (Exception)
            {
                // Processes can exit or reject access between discovery and inspection.
            }
            finally
            {
                process.Dispose();
            }
        }
    }
}
