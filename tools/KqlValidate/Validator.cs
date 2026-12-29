using Kusto.Language;
using Kusto.Language.Symbols;
using Kusto.Language.Syntax;

static class Validator
{
    public static GlobalState Database(IEnumerable<TableSymbol> tables) =>
        GlobalState.Default.WithDatabase(new DatabaseSymbol("Validation", tables));

    // Parse first so a semantic control cannot pass on a parser error.
    static (string Stage, KustoCode Code) Analyze(string text, GlobalState globals)
    {
        var parsed = KustoCode.Parse(text, globals);
        if (parsed.GetSyntaxDiagnostics().Any(d => d.Severity == DiagnosticSeverity.Error))
            return ("syntax", parsed);
        return ("semantic", parsed.Analyze(globals));
    }

    static string Describe(KustoCode code, Diagnostic diagnostic)
    {
        code.TryGetLineAndOffset(diagnostic.Start, out var line, out var column);
        return $"({line},{column}) {diagnostic.Severity} {diagnostic.Code}: {diagnostic.Message}";
    }

    public static bool CheckFile(string root, string path, GlobalState globals,
        IReadOnlyDictionary<string, TableSymbol>? fixtureInputs = null,
        IEnumerable<ColumnSymbol>? expectedOutputs = null)
    {
        var (stage, code) = Analyze(File.ReadAllText(Path.Combine(root, path)), globals);
        var diagnostics = code.GetDiagnostics();
        foreach (var diagnostic in diagnostics)
            Console.Error.WriteLine($"{path}{Describe(code, diagnostic)} [{stage}]");
        if (diagnostics.Any(d => d.Severity == DiagnosticSeverity.Error))
            return false;
        if (!code.HasSemantics || code.Syntax is not QueryBlock query || code.ResultType is not TableSymbol result)
        {
            Console.Error.WriteLine($"{path}: expected a semantically bound tabular query.");
            return false;
        }

        if (fixtureInputs != null)
        {
            var bindings = query.Statements.Select(s => s.Element).OfType<LetStatement>();
            foreach (var (alias, documented) in fixtureInputs)
            {
                var binding = bindings.FirstOrDefault(s => s.Name.SimpleName == alias);
                if (binding?.Expression is not DataTableExpression { ResultType: TableSymbol local })
                {
                    Console.Error.WriteLine($"{path}: expected a top-level datatable named '{alias}'.");
                    return false;
                }
                // A fixture can model a subset. Every field that it models must match the catalog.
                if (!CheckColumns(path, $"fixture '{alias}'", local.Columns, $"catalog '{documented.Name}'", documented))
                    return false;
            }
        }
        if (expectedOutputs != null && !CheckColumns(path, "manifest", expectedOutputs, "output", result))
            return false;

        Console.WriteLine($"PASS {path}");
        return true;
    }

    static bool CheckColumns(string path, string declaredIn, IEnumerable<ColumnSymbol> required,
        string comparedWith, TableSymbol table)
    {
        foreach (var field in required)
        {
            if (!table.TryGetColumn(field.Name, out var actual) ||
                (actual.Type != field.Type && !(field.Type == ScalarTypes.Dynamic && actual.Type is DynamicSymbol)))
            {
                Console.Error.WriteLine($"{path}: {field.Name} is {field.Type.Name} in {declaredIn}, " +
                    $"{actual?.Type.Name ?? "absent"} in {comparedWith}.");
                return false;
            }
        }
        return true;
    }

    public static bool CheckControls()
    {
        var globals = Database([new TableSymbol("Events", "(Label: string)")]);
        var controls = new[]
        {
            (Name: "invalid syntax", Text: "Events | where", Stage: "syntax", Error: "KS006"),
            (Name: "unknown column", Text: "Events | project MissingField", Stage: "semantic", Error: "KS142"),
            (Name: "invalid type", Text: "Events | where Label", Stage: "semantic", Error: "KS141")
        };
        bool passed = true;
        foreach (var control in controls)
        {
            var (stage, code) = Analyze(control.Text, globals);
            var errors = code.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).ToArray();
            if (stage == control.Stage && code.HasSemantics == (stage == "semantic") &&
                errors.Length == 1 && errors[0].Code == control.Error)
            {
                Console.WriteLine($"PASS control '{control.Name}' ({stage} {control.Error})");
            }
            else
            {
                Console.Error.WriteLine($"FAIL control '{control.Name}': expected {control.Stage} {control.Error}, " +
                    $"got {stage} [{string.Join(", ", errors.Select(d => Describe(code, d)))}].");
                passed = false;
            }
        }
        return passed;
    }
}
