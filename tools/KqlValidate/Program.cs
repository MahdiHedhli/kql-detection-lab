using System.Text.Json;
using System.Text.Json.Serialization;
using Kusto.Language.Symbols;

if (args.Length != 1)
{
    Console.Error.WriteLine("Usage: KqlValidate path/to/pack/kql-validation.json");
    return 2;
}

try
{
    var catalog = Read<Dictionary<string, SourceTable>>(Path.Combine(AppContext.BaseDirectory, "schemas.json"));
    var manifestPath = Path.GetFullPath(args[0]);
    var pack = Read<Pack>(manifestPath);
    var root = Path.GetDirectoryName(manifestPath)!;
    var declared = pack.Queries.Keys.Concat(pack.Fixtures.Keys).ToArray();
    var discovered = Directory.EnumerateFiles(root, "*.kql", SearchOption.AllDirectories)
        .Select(path => Path.GetRelativePath(root, path).Replace(Path.DirectorySeparatorChar, '/'))
        .ToArray();
    if (declared.Length == 0 || declared.Distinct().Count() != declared.Length)
        throw new InvalidDataException("The manifest must list each KQL file exactly once.");

    var differences = discovered.Except(declared).Select(path => $"unlisted: {path}")
        .Concat(declared.Except(discovered).Select(path => $"missing: {path}")).ToArray();
    if (differences.Length > 0)
        throw new InvalidDataException(string.Join(Environment.NewLine, differences));

    var tables = catalog.ToDictionary(pair => pair.Key, pair =>
        new TableSymbol(pair.Key, pair.Value.Columns.Select(column =>
            new ColumnSymbol(column.Key, ScalarType(column.Value)))));
    TableSymbol Source(string name) => tables.TryGetValue(name, out var table) ? table
        : throw new InvalidDataException($"Unknown catalog table '{name}' in {args[0]}.");

    bool passed = Validator.CheckControls();
    foreach (var (path, sources) in pack.Queries)
    {
        passed &= Validator.CheckFile(root, path, Validator.Database(sources.Select(Source)));
    }

    var fixtureDatabase = Validator.Database([]);
    foreach (var (path, fixture) in pack.Fixtures)
    {
        if (fixture.Outputs.Count == 0)
            throw new InvalidDataException($"{path}: declare the expected fixture verdict column.");
        var outputs = fixture.Outputs.Select(pair => new ColumnSymbol(pair.Key, ScalarType(pair.Value)));
        passed &= Validator.CheckFile(root, path, fixtureDatabase,
            fixture.Inputs.ToDictionary(pair => pair.Key, pair => Source(pair.Value)), outputs);
    }

    Console.WriteLine($"Static validation {(passed ? "passed" : "FAILED")} for the pack " +
        $"({pack.Queries.Count} queries, {pack.Fixtures.Count} fixtures). KQL rows were not executed.");
    return passed ? 0 : 1;
}
catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException or JsonException or ArgumentException)
{
    Console.Error.WriteLine($"Configuration or input error: {error.Message}");
    return 2;
}

static T Read<T>(string path) where T : class =>
    JsonSerializer.Deserialize<T>(File.ReadAllText(path), new JsonSerializerOptions
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        AllowDuplicateProperties = false,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true
    }) ?? throw new InvalidDataException($"Empty configuration: {path}");

static ScalarSymbol ScalarType(string name) =>
    ScalarTypes.GetSymbol(name) ?? throw new InvalidDataException($"Unknown Kusto scalar type '{name}'.");

record SourceTable(string Source, Dictionary<string, string> Columns);
record Pack(Dictionary<string, string[]> Queries, Dictionary<string, Fixture> Fixtures);
record Fixture(Dictionary<string, string> Inputs, Dictionary<string, string> Outputs);
