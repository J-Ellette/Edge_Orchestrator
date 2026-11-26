using EdgeOrchestrator.Contracts;
using System.Text.Json;

namespace EdgeOrchestrator.Service;

public sealed class PolicyEngine
{
    private static readonly HashSet<string> Catalog = new(StringComparer.OrdinalIgnoreCase)
    {
        "set_priority", "set_efficiency_mode", "fan_profile", "power_plan",
        "suspend_process", "kill_process", "restart_service", "recycle_files",
        "run_cleanup_tool", "notify"
    };

    private static readonly HashSet<string> ProtectedNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "System", "Registry", "smss.exe", "csrss.exe", "wininit.exe", "winlogon.exe",
        "services.exe", "lsass.exe", "lsaiso.exe", "svchost.exe", "dwm.exe",
        "fontdrvhost.exe", "MsMpEng.exe"
    };

    private readonly object _gate = new();
    private readonly List<DateTimeOffset> _autoActions = new();
    private readonly List<DateTimeOffset> _kills = new();

    public Decision Evaluate(ActionRequest request)
    {
        if (request.V != 1)
            return Deny(request, "message.v!=1");
        if (!Catalog.Contains(request.Action))
            return Deny(request, "action.not_in_catalog");
        if (!request.Params.TryGetValue("pid", out var pidValue) ||
            !TryInt(pidValue, out var pid) ||
            pid <= 0)
            return Deny(request, "invalid_pid");
        if (!request.Params.TryGetValue("start_time", out var timeValue) ||
            timeValue is not string startTime ||
            !DateTimeOffset.TryParse(startTime, out _))
            return Deny(request, "invalid_start_time");

        var image = GetString(request.Params, "image");
        if (string.IsNullOrWhiteSpace(image))
            return Deny(request, "missing_target_identity");
        var name = Path.GetFileName(image);
        if (ProtectedNames.Contains(name))
            return Deny(request, "protected_process.hard_list");
        if (request.Action == "kill_process" &&
            name.Equals("explorer.exe", StringComparison.OrdinalIgnoreCase))
            return Deny(request, "protected_process.explorer_kill");

        var now = DateTimeOffset.UtcNow;
        if (CheckRateLimit(request, now, out var rateRule))
            return Deny(request, rateRule);

        var isAuto = request.Action is "set_priority" or "set_efficiency_mode"
            or "fan_profile" or "notify";
        if (string.Equals(request.Source, "manager", StringComparison.OrdinalIgnoreCase)
            || !isAuto)
        {
            return new Decision
            {
                RequestId = request.Id,
                Verdict = "ask",
                Rule = $"tier.{request.Action}=ask",
                Expires = now.AddMinutes(15).ToString("O")
            };
        }

        return new Decision
        {
            RequestId = request.Id,
            Verdict = "allow",
            Rule = $"tier.{request.Action}=auto"
        };
    }

    private bool CheckRateLimit(ActionRequest request, DateTimeOffset now, out string rule)
    {
        lock (_gate)
        {
            _autoActions.RemoveAll(x => x < now.AddMinutes(-1));
            _kills.RemoveAll(x => x < now.AddMinutes(-10));

            if (request.Action == "kill_process" && _kills.Count >= 3)
            {
                rule = "rate_limit.kills_10m";
                return true;
            }
            if (request.Action is "set_priority" or "set_efficiency_mode"
                or "fan_profile" or "notify")
            {
                if (_autoActions.Count >= 10)
                {
                    rule = "rate_limit.auto_1m";
                    return true;
                }
                _autoActions.Add(now);
            }
            if (request.Action == "kill_process")
                _kills.Add(now);
        }
        rule = "";
        return false;
    }

    private static Decision Deny(ActionRequest request, string rule) => new()
    {
        RequestId = request.Id,
        Verdict = "deny",
        Rule = rule
    };

    private static bool TryInt(object? value, out int result) =>
        value switch
        {
            int i => (result = i) > 0,
            JsonElement j => j.ValueKind == JsonValueKind.Number
                ? j.TryGetInt32(out result)
                : int.TryParse(j.GetString(), out result),
            _ => int.TryParse(value?.ToString(), out result)
        };

    private static string GetString(Dictionary<string, object?> values, string key) =>
        values.TryGetValue(key, out var value) ? value?.ToString() ?? "" : "";

}
