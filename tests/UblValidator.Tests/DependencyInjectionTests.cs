using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Xunit;

namespace UblValidator.Tests;

public sealed class DependencyInjectionTests : IDisposable
{
    private const string Rules = """
        <schema xmlns="http://purl.oclc.org/dsdl/schematron" queryBinding="xslt3">
          <let name="currency" value="'TRY'"/>
          <pattern>
            <rule context="*:Invoice">
              <assert test="*:DocumentCurrencyCode = $currency">Currency must be <value-of select="$currency"/>.</assert>
            </rule>
          </pattern>
        </schema>
        """;

    private readonly string _path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.sch");

    public DependencyInjectionTests() => File.WriteAllText(_path, Rules);

    public void Dispose() => File.Delete(_path);

    private static async Task<ServiceProvider> StartAsync(Action<IServiceCollection> configure)
    {
        var services = new ServiceCollection();
        configure(services);
        var provider = services.BuildServiceProvider();
        foreach (var hostedService in provider.GetServices<IHostedService>())
        {
            await hostedService.StartAsync(TestContext.Current.CancellationToken);
        }
        return provider;
    }

    [Fact]
    public async Task Validator_is_registered_once_as_a_singleton()
    {
        await using var provider = await StartAsync(s => s.AddUblValidator().AddUblValidator());

        Assert.Same(provider.GetRequiredService<UblDocumentValidator>(), provider.GetRequiredService<UblDocumentValidator>());
        Assert.Empty(provider.GetServices<IHostedService>());
    }

    [Fact]
    public async Task Own_rules_are_registered_by_name_and_run_with_their_variables()
    {
        await using var provider = await StartAsync(s => s.AddUblValidator(o => o
            .WarmupOnStartup(RuleSet.GibEFatura)
            .AddSchematronFile("company", _path, new Dictionary<string, string> { ["currency"] = "'EUR'" })));

        var validator = provider.GetRequiredService<UblDocumentValidator>();
        var companyRules = provider.GetRequiredKeyedService<RuleSet>("company");
        Assert.Same(companyRules, provider.GetRequiredKeyedService<RuleSet>("company"));

        await using var stream = Samples.Open("TicariFaturaOrnegi.xml");
        var report = await validator.ValidateAsync(stream, companyRules, TestContext.Current.CancellationToken);

        Assert.Equal("company", report.RuleSetName);
        Assert.Equal("Currency must be EUR.", Assert.Single(report.Issues).Message);
    }

    [Fact]
    public async Task Warmup_is_logged_with_the_rule_set_version()
    {
        var messages = new List<string>();
        await using var provider = await StartAsync(s => s
            .AddLogging(b => b.AddProvider(new ListLoggerProvider(messages)))
            .AddUblValidator(o => o.WarmupOnStartup(RuleSet.GibEArsiv)));

        Assert.Contains(messages, m => m.StartsWith("Rule set 'GIB UBL-TR e-Arşiv' 2026.07.27 ready in", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Repeated_rule_set_is_warmed_up_once()
    {
        var messages = new List<string>();
        await using var provider = await StartAsync(s => s
            .AddLogging(b => b.AddProvider(new ListLoggerProvider(messages)))
            .AddUblValidator(o => o
                .WarmupOnStartup(RuleSet.GibEFatura, RuleSet.GibEFatura)
                .WarmupOnStartup(RuleSet.GibEFatura)));

        Assert.Single(messages);
    }

    [Fact]
    public async Task Broken_rules_stop_the_application_at_startup()
    {
        File.WriteAllText(_path, "<schema xmlns=\"http://purl.oclc.org/dsdl/schematron\"><pattern><rule context=\"((\"><assert test=\"1\"/></rule></pattern></schema>");

        await Assert.ThrowsAnyAsync<Exception>(() => StartAsync(s => s.AddUblValidator(o => o.AddSchematronFile("company", _path))));
    }

    [Fact]
    public void Missing_rule_file_and_duplicate_names_are_refused()
    {
        var services = new ServiceCollection();

        Assert.Throws<FileNotFoundException>(() => services.AddUblValidator(o => o.AddSchematronFile("company", "missing.sch")));
        services.AddUblValidator(o => o.AddSchematronFile("company", _path));
        Assert.Throws<ArgumentException>(() => services.AddUblValidator(o => o.AddSchematronFile("company", _path)));
    }

    private sealed class ListLoggerProvider(List<string> messages) : ILoggerProvider
    {
        public ILogger CreateLogger(string categoryName) => new ListLogger(messages);

        public void Dispose()
        {
        }

        private sealed class ListLogger(List<string> messages) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state)
                where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            {
                lock (messages)
                {
                    messages.Add(formatter(state, exception));
                }
            }
        }
    }
}
