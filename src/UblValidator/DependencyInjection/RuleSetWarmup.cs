using System.Diagnostics;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace UblValidator;

/// <summary>Compiles rule sets while the host starts. An exception here stops the host from starting.</summary>
internal sealed partial class RuleSetWarmup(IReadOnlyList<RuleSet> ruleSets, ILogger? logger) : IHostedService
{
    private readonly ILogger _logger = logger ?? NullLogger.Instance;

    public Task StartAsync(CancellationToken cancellationToken)
    {
        foreach (var ruleSet in ruleSets)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var started = Stopwatch.GetTimestamp();
            ruleSet.Warmup();
            if (_logger.IsEnabled(LogLevel.Information))
            {
                var elapsed = Stopwatch.GetElapsedTime(started);
                LogReady(ruleSet.Name, ruleSet.Version ?? "unversioned", elapsed.TotalSeconds);
            }
        }
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    [LoggerMessage(Level = LogLevel.Information, Message = "Rule set '{RuleSet}' {Version} ready in {Seconds:0.0} s")]
    private partial void LogReady(string ruleSet, string version, double seconds);
}
