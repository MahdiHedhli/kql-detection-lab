# Validate a KQL pack

From the repository root, use the .NET SDK pinned in `global.json`. The first restore downloads the NuGet package and verifies it against the committed lock file.

```sh
dotnet restore tools/KqlValidate/KqlValidate.csproj --locked-mode
dotnet run --project tools/KqlValidate/KqlValidate.csproj -c Release --no-restore -- \
  application-exploitation/artex-cyberstrikeai/kql-validation.json
```

The CLI reads each whole KQL file, checks its syntax, then runs the Microsoft Kusto.Language semantic analyzer. It requires a bound tabular result. Errors include the path, 1-based line and column, stage, and Kusto diagnostic code. Warnings are printed. Exit code 0 means all checks passed, 1 means a validation check failed, and 2 indicates a usage, file, or configuration error. [Microsoft's parser and semantic analysis reference](https://learn.microsoft.com/en-us/kusto/api/netfx/kusto-language-parse-queries)

## Validate another pack

1. Place a `kql-validation.json` in the pack directory. List every `.kql` beneath it exactly once under `queries` or `fixtures`, using paths relative to that directory and forward slashes. The CLI reports missing and unlisted files. Use an empty object for a group with no entries.
2. For each query, list the source tables it may read. Add new tables or columns to [schemas.json](schemas.json) with a Microsoft documentation URL and the documented scalar types. The catalog contains the columns used by the enrolled packs. Each query sees only its listed tables.
3. For each fixture, map top-level synthetic datatable names to their documented source tables under `inputs`. Scope mappings and expected-results datatables are local test data and can be omitted from this mapping. The analyzer binds each fixture with an empty database and compares the names and types of modeled input columns to the catalog. Under `outputs`, list the columns used to read the verdict and their expected types. Extra output columns are allowed.
4. Run the command above with the new manifest and add that invocation to the static analysis job in [the workflow](../../.github/workflows/kql-validation.yml). The [ARTEX manifest](../../application-exploitation/artex-cyberstrikeai/kql-validation.json) is a working example.

Three built-in negative controls require exactly one error from the expected stage of the pinned analyzer. A missing predicate must fail parsing with `KS006`. An unknown column must pass parsing and fail binding with `KS142`. A string used as a predicate must pass parsing and fail binding with `KS141`.

## Interpreting a pass

A static pass verifies that the submitted text parses, names and types bind against the supplied schemas, and the checked fixture columns have the declared types. Kusto.Language does not execute the pipeline or calculate a fixture verdict. The Python CI job runs the pack's synthetic reference models in a separate checkout and checks fixture consistency. Running the four fixtures in a compatible Kusto engine is the separate check for row counts, joins, time windows and verdict values. Tenant schema availability, telemetry coverage and detection effectiveness need evidence from the target environment.

The initial catalog was checked against the linked Azure Monitor and Microsoft Defender XDR table references on 2026-12-08. The validator uses the committed catalog during analysis and requires no tenant connection or credentials.
