using EdgeOrchestrator.Contracts;
using EdgeOrchestrator.Service;

namespace EdgeOrchestrator.Tests;

public class PolicyEngineTests
{
    [Fact]
    public void WatcherPriorityIsAllowed()
    {
        var decision = new PolicyEngine().Evaluate(Request("set_priority", "watcher"));

        Assert.Equal("allow", decision.Verdict);
        Assert.Equal("tier.set_priority=auto", decision.Rule);
    }

    [Fact]
    public void ManagerPriorityRequiresApproval()
    {
        var decision = new PolicyEngine().Evaluate(Request("set_priority", "manager"));

        Assert.Equal("ask", decision.Verdict);
        Assert.NotNull(decision.Expires);
    }

    [Fact]
    public void ProtectedProcessIsDenied()
    {
        var request = Request("kill_process", "watcher");
        request.Params["image"] = @"C:\Windows\System32\lsass.exe";

        var decision = new PolicyEngine().Evaluate(request);

        Assert.Equal("deny", decision.Verdict);
        Assert.Equal("protected_process.hard_list", decision.Rule);
    }

    [Fact]
    public void UnknownActionIsDenied()
    {
        var request = Request("delete_registry", "watcher");

        var decision = new PolicyEngine().Evaluate(request);

        Assert.Equal("deny", decision.Verdict);
        Assert.Equal("action.not_in_catalog", decision.Rule);
    }

    [Fact]
    public void KillAlwaysRequiresApproval()
    {
        var decision = new PolicyEngine().Evaluate(Request("kill_process", "watcher"));

        Assert.Equal("ask", decision.Verdict);
    }

    private static ActionRequest Request(string action, string source) => new()
    {
        Id = "a_test",
        Source = source,
        Action = action,
        Params = new Dictionary<string, object?>
        {
            ["pid"] = 1234,
            ["start_time"] = "2026-11-26T15:02:11Z",
            ["image"] = @"C:\Apps\teams.exe"
        }
    };
}
