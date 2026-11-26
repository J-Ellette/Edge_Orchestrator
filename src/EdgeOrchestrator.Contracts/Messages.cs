using System.Text.Json.Serialization;

namespace EdgeOrchestrator.Contracts;

public sealed record Finding
{
    [JsonPropertyName("type")] public string Type { get; init; } = "finding";
    [JsonPropertyName("v")] public int V { get; init; } = 1;
    [JsonPropertyName("id")] public required string Id { get; init; }
    [JsonPropertyName("ts")] public required string Ts { get; init; }
    [JsonPropertyName("watcher")] public required string Watcher { get; init; }
    [JsonPropertyName("kind")] public required string Kind { get; init; }
    [JsonPropertyName("severity")] public required string Severity { get; init; }
    [JsonPropertyName("target")] public required ProcessTarget Target { get; init; }
    [JsonPropertyName("evidence")] public Dictionary<string, object?> Evidence { get; init; } = new();
    [JsonPropertyName("suggested")] public SuggestedAction? Suggested { get; init; }
    [JsonPropertyName("needs_reasoning")] public bool NeedsReasoning { get; init; }
}

public sealed record ProcessTarget
{
    [JsonPropertyName("pid")] public int Pid { get; init; }
    [JsonPropertyName("start_time")] public required string StartTime { get; init; }
    [JsonPropertyName("image")] public required string Image { get; init; }
    [JsonPropertyName("signer")] public string? Signer { get; init; }
    [JsonPropertyName("session")] public int Session { get; init; }
}

public sealed record SuggestedAction
{
    [JsonPropertyName("action")] public required string Action { get; init; }
}

public sealed record ActionRequest
{
    [JsonPropertyName("type")] public string Type { get; init; } = "action_request";
    [JsonPropertyName("v")] public int V { get; init; } = 1;
    [JsonPropertyName("id")] public required string Id { get; init; }
    [JsonPropertyName("source")] public required string Source { get; init; }
    [JsonPropertyName("case_id")] public string? CaseId { get; init; }
    [JsonPropertyName("action")] public required string Action { get; init; }
    [JsonPropertyName("params")] public Dictionary<string, object?> Params { get; init; } = new();
    [JsonPropertyName("reason")] public string? Reason { get; init; }
}

public sealed record Decision
{
    [JsonPropertyName("type")] public string Type { get; init; } = "decision";
    [JsonPropertyName("v")] public int V { get; init; } = 1;
    [JsonPropertyName("request_id")] public required string RequestId { get; init; }
    [JsonPropertyName("verdict")] public required string Verdict { get; init; }
    [JsonPropertyName("rule")] public required string Rule { get; init; }
    [JsonPropertyName("expires")] public string? Expires { get; init; }
}
