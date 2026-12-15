namespace UblValidator;

/// <summary>
/// Options for <c>AddUblValidator</c>: which rule sets to compile at startup, and your own rule files.
/// </summary>
public sealed class UblValidatorOptions
{
    private readonly List<RuleSet> _warmup = [];
    private readonly Dictionary<string, RuleSet> _schematronFiles = new(StringComparer.Ordinal);

    internal IReadOnlyList<RuleSet> RuleSetsToWarmUp => _warmup;

    internal IReadOnlyDictionary<string, RuleSet> SchematronFiles => _schematronFiles;

    /// <summary>
    /// Compiles these rule sets while the application starts, instead of during the first validation.
    /// </summary>
    /// <remarks>
    /// Compiling the GİB rules takes about two seconds. Without this, the first request that validates a document
    /// waits for it. With it, the application starts a little slower, and a broken rule set stops the application
    /// from starting instead of failing a request. Each compiled rule set is logged at information level with its
    /// version and the time it took. Naming a rule set more than once is harmless: it is compiled only once.
    /// </remarks>
    /// <param name="ruleSets">The rule sets, for example <see cref="RuleSet.GibEFatura"/> and <see cref="RuleSet.GibEArsiv"/>.</param>
    /// <returns>These options, to chain calls.</returns>
    public UblValidatorOptions WarmupOnStartup(params RuleSet[] ruleSets)
    {
        ArgumentNullException.ThrowIfNull(ruleSets);
        foreach (var ruleSet in ruleSets)
        {
            ArgumentNullException.ThrowIfNull(ruleSet, nameof(ruleSets));
            if (!_warmup.Contains(ruleSet))
            {
                _warmup.Add(ruleSet);
            }
        }
        return this;
    }

    /// <summary>
    /// Loads your own Schematron rules from a file, registers them under <paramref name="name"/>, and compiles
    /// them at startup.
    /// </summary>
    /// <remarks>
    /// The rule set is created once and shared, so the rules are compiled only once. Inject it with the name as
    /// the key: <c>[FromKeyedServices("company")] RuleSet companyRules</c>. The application does not start if the
    /// file is missing or its rules do not compile.
    /// </remarks>
    /// <param name="name">Key in the service container, also shown in reports as <see cref="ValidationReport.RuleSetName"/>.</param>
    /// <param name="path">Path of the Schematron schema. Includes are resolved relative to it.</param>
    /// <param name="variables">
    /// Optional values for schema-level <c>let</c> variables, replacing the values written in the file. Each value
    /// is an XPath expression, so quote strings: <c>"'earchive'"</c>.
    /// </param>
    /// <returns>These options, to chain calls.</returns>
    /// <exception cref="ArgumentException">A rule set with this name was already added.</exception>
    /// <exception cref="FileNotFoundException">The file does not exist.</exception>
    public UblValidatorOptions AddSchematronFile(
        string name,
        string path,
        IReadOnlyDictionary<string, string>? variables = null)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        if (_schematronFiles.ContainsKey(name))
        {
            throw new ArgumentException($"A rule set named '{name}' was already added.", nameof(name));
        }

        var ruleSet = RuleSet.FromSchematronFile(path, name, variables);
        _schematronFiles.Add(name, ruleSet);
        _warmup.Add(ruleSet);
        return this;
    }
}
