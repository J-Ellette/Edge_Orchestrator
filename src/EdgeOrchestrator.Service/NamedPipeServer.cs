using System.IO.Pipes;
using System.Text;
using System.Text.Json;
using EdgeOrchestrator.Contracts;

namespace EdgeOrchestrator.Service;

public sealed class NamedPipeServer(
    ILogger<NamedPipeServer> logger,
    PolicyEngine policy,
    AuditStore store)
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public void Start(CancellationToken stoppingToken)
    {
        _ = Task.Run(() => AcceptLoopAsync(stoppingToken), stoppingToken);
    }

    private async Task AcceptLoopAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await using var pipe = new NamedPipeServerStream(
                "edgeorch", PipeDirection.InOut, NamedPipeServerStream.MaxAllowedServerInstances,
                PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
            try
            {
                await pipe.WaitForConnectionAsync(stoppingToken);
                await HandleAsync(pipe);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Named pipe connection failed");
            }
        }
    }

    private async Task HandleAsync(NamedPipeServerStream pipe)
    {
        using var reader = new StreamReader(pipe, Encoding.UTF8, leaveOpen: true);
        await using var writer = new StreamWriter(pipe, Encoding.UTF8, leaveOpen: true) { AutoFlush = true };
        var line = await reader.ReadLineAsync();
        if (string.IsNullOrWhiteSpace(line))
            return;

        try
        {
            using var document = JsonDocument.Parse(line);
            if (document.RootElement.GetProperty("type").GetString() != "action_request")
                throw new InvalidDataException("Unsupported pipe message type");
            var request = JsonSerializer.Deserialize<ActionRequest>(line, JsonOptions)
                ?? throw new InvalidDataException("Invalid action request");
            var decision = policy.Evaluate(request);
            var target = request.Params.TryGetValue("image", out var image)
                ? image?.ToString() ?? request.Params.GetValueOrDefault("pid")?.ToString()
                : request.Params.GetValueOrDefault("pid")?.ToString();
            store.WriteDecision(request.Source, request.Action, target ?? "", decision.Verdict, decision.Rule);
            await writer.WriteLineAsync(JsonSerializer.Serialize(decision));
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Rejected invalid pipe message");
            await writer.WriteLineAsync("""{"type":"decision","v":1,"verdict":"deny","rule":"message.invalid"}""");
        }
    }
}
