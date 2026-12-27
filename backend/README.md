# RepoScope Backend

.NET backend for RepoScope repository analyzer.

## Projects

### RepoScope.Core

Core analysis library containing:
- Data models (`Models/`)
- Repository analyzer service (`Services/`)

**Key Components:**
- `RepoAnalyzer` - Main analyzer using LibGit2Sharp
- `RepoMetrics` - Aggregated metrics model
- `CommitInfo` - Individual commit data

### RepoScope.Cli

Command-line interface built with System.CommandLine.

**Commands:**
- `analyze` - Output JSON metrics
- `summary` - Print human-readable summary
- `report` - Generate HTML report

### RepoScope.Core.Tests

Unit tests using xUnit.

## Building

```bash
# Restore dependencies
dotnet restore

# Build all projects
dotnet build

# Run tests
dotnet test

# Run CLI
dotnet run --project src/RepoScope.Cli/RepoScope.Cli.csproj -- summary .
```

## Architecture

The backend follows a clean architecture:

1. **Models** - Pure data classes
2. **Services** - Business logic and Git operations
3. **CLI** - User interface layer

## Dependencies

- **LibGit2Sharp** - Git repository access
- **System.CommandLine** - CLI framework
- **xUnit** - Testing framework

## Development

Requires .NET 8 SDK. Follow standard .NET coding conventions.

### Qualify large commits

Build the CLI in Release mode in two checkouts, one baseline and one candidate. With
Python 3, Git and .NET 8 available, run this command from the candidate's backend:

```sh
python3 bench/compare_patch_scaling.py /path/to/baseline/reposcope.dll /path/to/candidate/reposcope.dll
```

The benchmark creates disposable local repositories, alternates fresh CLI processes,
compares the complete JSON byte for byte, and prints median end-to-end wall time.
It checks multi-file root commits and mixed histories (a rename, deletion, binary
entry, a two-parent merge and an empty commit). Use `--sizes 32 128 256 --trials 3`
to change the fixture sizes and repeat count. Results include process startup and
are not a CI timing threshold.
