# SecureHive.ErrorOr

[![PR Validation](https://github.com/Neskatin/ErrorOr/actions/workflows/pr.yml/badge.svg)](https://github.com/Neskatin/ErrorOr/actions/workflows/pr.yml)
[![Nightly](https://github.com/Neskatin/ErrorOr/actions/workflows/nightly.yml/badge.svg)](https://github.com/Neskatin/ErrorOr/actions/workflows/nightly.yml)
[![Deployment](https://github.com/Neskatin/ErrorOr/actions/workflows/deployment.yml/badge.svg)](https://github.com/Neskatin/ErrorOr/actions/workflows/deployment.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)

A lightweight, discriminated union library for C# that represents the outcome of an operation as either a **value** or one or more **errors**. Designed for clean, explicit error handling without exceptions.

## Packages

| Package                      | Description                                                                              |
|------------------------------|------------------------------------------------------------------------------------------|
| **SecureHive.ErrorOr**       | Core library — `ErrorOr<TValue>`, `ErrorOr<T1, …, T4>`, `Error`, `ErrorType`, and `Result` types. |
| **SecureHive.ErrorOr.Analyzers** | Roslyn analyzers — enforces explicit and safe consumption of `ErrorOr` results.     |
| **SecureHive.ErrorOr.Http**  | ASP.NET Core integration — maps `ErrorOr` results to RFC 7807 Problem Details responses. |
| **SecureHive.ErrorOr.Xunit** | xUnit test helpers — assertions and extensions for testing `ErrorOr` results.            |

## Installation

The packages are published to [GitHub Packages](https://github.com/Neskatin/ErrorOr/packages).
Add the feed once with a personal access token with the `read:packages` scope:

```bash
dotnet nuget add source https://nuget.pkg.github.com/Neskatin/index.json -n GitHub -u <github-user> -p <token> --store-password-in-clear-text
dotnet add package SecureHive.ErrorOr
```

On Windows, you can omit `--store-password-in-clear-text`.

## Getting Started

### Creating Successful Results

```csharp
// Implicit conversion from a value
ErrorOr<int> result = 42;

// Using the static factory
ErrorOr<string> result = ErrorOr<string>.Success("hello");

// Semantic result types for common operations
ErrorOr<Success> result = Result.Success;
ErrorOr<Created> result = Result.Created;
ErrorOr<Updated> result = Result.Updated;
ErrorOr<Deleted> result = Result.Deleted;
```

### Creating Error Results

```csharp
// Implicit conversion from an Error
ErrorOr<int> result = Error.NotFound("User.NotFound", "User was not found.");

// Multiple errors
ErrorOr<int> result = new List<Error>
{
    Error.Validation("Name.Empty", "Name must not be empty."),
    Error.Validation("Age.Invalid", "Age must be positive."),
};

// With metadata
ErrorOr<int> result = Error.Failure(
    code: "Order.Limit",
    description: "Order exceeds maximum.",
    metadata: new Dictionary<string, object> { { "max", 100 } }
);
```

### Error Origins

Every error factory automatically captures the caller's source file, line number, and member name through compiler-provided caller information. No runtime stack trace is captured.

```csharp
var error = Error.NotFound("User.NotFound", "User was not found.");
var location = error.Origin;
Console.WriteLine(location); // /path/to/UserService.cs:87 in GetUserAsync
```

Origin information is excluded from System.Text.Json serialization, error equality, and hashing. `Error.ToString()` retains its existing format; format `error.Origin` explicitly for internal diagnostics.

`AddToActivity()` and `FailIfError()` include each error's origin in activity events, with structured `error.origin.file`, `error.origin.line`, and `error.origin.member` event tags. `FailIfError()` also includes the first error's origin in the activity status description. HTTP activity error logging includes origins in its configured errors tag.

Exceptions from `ThrowIfError()`, `ThrowOnlyInDebug()`, and accessing `Value` on a failed result include the errors and their creation locations in the message. These creation locations supplement the exception's normal stack trace, which identifies where the exception was thrown.

The location identifies error creation: cached errors retain their initialization location. Custom factory wrappers must accept and explicitly forward caller information to preserve the original caller. A default `Error` has no origin information.

Adding caller parameters changes the factory signatures; existing compiled consumers must be rebuilt against this version.

### Consuming Results

```csharp
ErrorOr<User> result = await GetUserAsync(id);

if (result.IsError)
{
    // Access errors
    var firstError = result.FirstError;
    var allErrors = result.Errors;
}
else
{
    // Access the value
    var user = result.Value;
}
```

### Pattern Matching with `switch`

`ErrorOr` types are C# unions, so you can match them directly. The compiler checks that every case is handled (warning `CS8509`), and matching does not box value types.

```csharp
var message = result switch
{
    User user => $"Found {user.Name}",
    IReadOnlyList<Error> errors => $"Failed: {errors[0].Description}",
};
```

A `default` instance holds neither a value nor errors. For reference types it matches the `null` pattern, so add a `null` arm if a result might be uninitialized; otherwise the switch throws `SwitchExpressionException`. For value types such as `ErrorOr<int>`, `default` matches the value case with the default value, as `IsError` and `Value` always have.

### Pattern Matching with `Match`

```csharp
var message = result.Match(
    onValue: user => $"Found {user.Name}",
    onError: errors => $"Failed: {errors[0].Description}"
);
```

### Multiple Result Types

`ErrorOr<T1, T2>`, `ErrorOr<T1, T2, T3>`, and `ErrorOr<T1, T2, T3, T4>` represent one of several success values or errors. Each value is stored in its own field, so value types are never boxed.

```csharp
ErrorOr<Created, Updated> Upsert(User user) =>
    Exists(user.Id) ? Result.Updated : Result.Created;

var message = Upsert(user) switch
{
    Created => "created",
    Updated => "updated",
    IReadOnlyList<Error> errors => errors[0].Description,
};

// Delegate-based alternative
var text = Upsert(user).Match(
    onValue1: _ => "created",
    onValue2: _ => "updated",
    onError: errors => errors[0].Description
);
```

They support the same factories (`Success`, `Failure`), implicit conversions, `IsError`, `Errors`, `FirstError`, activity, and throw helpers as `ErrorOr<TValue>`. They have no `Value` property; use pattern matching or `Match` instead. `Match` throws `InvalidOperationException` on a `default` instance.

### Throwing on Errors

```csharp
result.ThrowIfError();      // Throws ErrorOrException when errors are present.
result.ThrowOnlyInDebug();  // Throws only when the call site is compiled with DEBUG.
```

### Error Types

| ErrorType      | Description                 |
|----------------|-----------------------------|
| `Failure`      | General failure             |
| `Unexpected`   | Unexpected / internal error |
| `Validation`   | Invalid input               |
| `Conflict`     | State conflict              |
| `NotFound`     | Resource not found          |
| `Unauthorized` | Authentication required     |
| `Forbidden`    | Insufficient permissions    |

## Roslyn Analyzers (`SecureHive.ErrorOr.Analyzers`)

The analyzer package reports a warning when an `ErrorOr` result is ignored:

```csharp
GetUser(id);      // SHEO001
_ = GetUser(id);  // Explicitly ignored
```

It also requires `IsError` to prove that the result is successful before `Value` is accessed:

```csharp
ErrorOr<User> result = GetUser(id);

if (result.IsError)
    return result.Errors;

var user = result.Value;
```

| Rule ID   | Description                                                                   |
|-----------|-------------------------------------------------------------------------------|
| `SHEO001` | An `ErrorOr` return value must be used or explicitly assigned to discard `_`. |
| `SHEO002` | `Value` must only be accessed on a path where `IsError` is known to be false.  |

## ASP.NET Core Integration (`SecureHive.ErrorOr.Http`)

Automatically converts `ErrorOr` results into appropriate HTTP responses with Problem Details.

```csharp
app.MapGet("/users/{id}", async (int id, UserService service) =>
    (await service.GetUserAsync(id)).MatchResponse()
);
```

Errors are also written to `Activity.Current` by default as a newline-separated string:

```csharp
ErrorOrOptions.ActivityErrorsPropertyName = "error.details";
ErrorOrOptions.ActivityErrorLoggingEnabled = false;
```

**Error type → HTTP status code mapping:**

| ErrorType    | HTTP Status               |
|--------------|---------------------------|
| Failure      | 412 Precondition Failed   |
| Unexpected   | 500 Internal Server Error |
| Validation   | 400 Bad Request           |
| Conflict     | 409 Conflict              |
| NotFound     | 404 Not Found             |
| Unauthorized | 401 Unauthorized          |
| Forbidden    | 403 Forbidden             |

`MatchResponse()` is also available for `ErrorOr<T1, …, T4>` and maps whichever success value is present:

```csharp
app.MapPut("/users/{id}", async (int id, User user, UserService service) =>
    await service.UpsertAsync(id, user).MatchResponse() // ErrorOr<Created, Updated>
);
```

Successful result types are also mapped automatically:

| Result Type           | HTTP Response      |
|-----------------------|--------------------|
| `Success` / `Updated` | 200 OK             |
| `Created`             | 201 Created        |
| `Deleted`             | 204 No Content     |
| Other values          | 200 OK (with body) |

## xUnit Test Helpers (`SecureHive.ErrorOr.Xunit`)

### Extension Methods

```csharp
// Throws XunitException if the result contains errors (useful in Arrange/Act steps)
result.ThrowIfErrorResult();
```

### Assertions

```csharp
// Assert error / success state
AssertErrorOr.IsError(result);
AssertErrorOr.NotError(result);

// Compare errors
AssertErrorOr.ErrorsEqual(expected, actual);
AssertErrorOr.ContainsError(result, Error.NotFound());

// Assert on specific error properties
AssertErrorOr.IsErrorCode("User.NotFound", result);
AssertErrorOr.IsErrorDescription("User was not found.", result);

// Assert on metadata
AssertErrorOr.IsErrorMetadata(new Dictionary<string, object> { { "id", 1 } }, result);
AssertErrorOr.ContainsErrorMetadata(new Dictionary<string, object> { { "id", 1 } }, result);
```

## Development

### Prerequisites

- [.NET SDK 11](https://dotnet.microsoft.com/download) (the exact version is pinned in `global.json`)
- `make` (optional, for the shortcuts below)

### Getting started

```bash
make restore   # restore local tools and NuGet packages
make build     # build the solution
make test      # run all tests
```

Before you open a pull request, run all checks at once:

```bash
make check     # restore, build, test, lint, license
```

#### Make targets

| Target          | Description                                                  |
|-----------------|--------------------------------------------------------------|
| `make help`     | List all targets                                             |
| `make restore`  | Restore local dotnet tools and NuGet packages                |
| `make build`    | Build the solution                                           |
| `make test`     | Run all tests                                                |
| `make coverage` | Run tests with code coverage and create an HTML report       |
| `make format`   | Apply code formatting                                        |
| `make lint`     | Check code formatting without changing files                 |
| `make license`  | Check the licenses of all NuGet packages                     |
| `make outdated` | List outdated NuGet packages                                 |
| `make version`  | Show the version calculated by GitVersion                    |
| `make clean`    | Remove build output and test results                         |
| `make check`    | Run all pre-PR checks                                        |

Use `CONFIGURATION=Release` to build in release mode, e.g. `make build CONFIGURATION=Release`.

Without `make`, use the `dotnet` CLI directly:

```bash
dotnet tool restore
dotnet build
dotnet test
dotnet format
```

#### Private GitHub Packages

Packages matching `SecureHive.*` are restored from GitHub Packages. CI authenticates
this source automatically. Locally, authenticate once with a personal access token
with the `read:packages` scope:

```bash
dotnet nuget update source GitHub -u <github-user> -p <token> --store-password-in-clear-text
```

On Windows, you can omit `--store-password-in-clear-text`.

### Project structure

```text
.
├── src/                       # Library projects (packed as NuGet packages)
├── tests/                     # Test projects (xUnit v3, Microsoft.Testing.Platform)
├── benchmarks/                # BenchmarkDotNet benchmarks (see benchmarks/README.md)
├── .github/                   # Workflows, issue and pull request templates
├── Directory.Build.props      # Shared build and package settings
├── Directory.Packages.props   # Central package versions
├── global.json                # Pinned .NET SDK and test runner
├── GitVersion.yml             # Versioning configuration
├── NuGet.config               # Package sources and source mapping
├── renovate.json5             # Dependency update configuration
└── AGENTS.md                  # Instructions for AI coding agents
```

Conventions:

- Put production projects in `src/` and test projects in `tests/`.
- Name test projects `<Project>.Test` and `<Project>.IntegrationTest`. They get access
  to `internal` members of `<Project>` automatically.
- Projects in `tests/` reference xUnit, code coverage, and TRX reporting automatically.
  Do not add these packages again.
- Add package versions only to `Directory.Packages.props`, never to a project file.
- Commit the `packages.lock.json` files. CI restores in locked mode and fails if
  they are out of date.

Example: add a library and its tests

```bash
dotnet new classlib -o src/My.Library
dotnet new console -o tests/My.Library.Test
dotnet sln add src/My.Library tests/My.Library.Test
dotnet add tests/My.Library.Test reference src/My.Library
```

### CI/CD

All workflows use the reusable workflows from
[Neskatin/Workflows](https://github.com/Neskatin/Workflows).

| Workflow                                            | Trigger                                    | What it does                                                         |
|-----------------------------------------------------|--------------------------------------------|----------------------------------------------------------------------|
| [PR Validation](.github/workflows/pr.yml)           | Pull requests to `main`, manual            | Lint, test, build, and pack (no publishing)                          |
| [Nightly](.github/workflows/nightly.yml)            | Daily at 02:00 UTC on `main`, manual       | Lint, test, build, and NuGet Audit (fails on high vulnerabilities)   |
| [Deployment](.github/workflows/deployment.yml)      | Push to `main` with changes in `src/` etc. | Version, pack, publish to GitHub Packages, tag `v<version>` and `latest` |

Publishing and tagging run in the GitHub Environment `ErrorOr`. Add protection
rules there if releases need an approval.

### Versioning

Versions are calculated by [GitVersion](https://gitversion.net) from git history and
`v`-prefixed tags. By default, each release increments the patch version. To bump a
different part, add one of these to a commit message (the
[pull request template](.github/pull_request_template.md) has a block for it):

```text
+semver: major
+semver: minor
+semver: patch
```

Run `make version` to see the version for the current commit.

### Dependency updates

[Renovate](https://docs.renovatebot.com) opens pull requests for NuGet packages, the
.NET SDK in `global.json`, and the tools in `dotnet-tools.json` once a month. Minor
and patch NuGet updates are grouped, major updates get their own pull request.
Security updates ignore the schedule. Nothing is merged automatically.

### License compliance

`make license` checks all direct and transitive packages against the allowed licenses
in `nuget-allowed-types.json`. Run it whenever you add or update a package. Use the
other `nuget-*.json` files to ignore packages or to fix packages with missing or
wrong license information.

### AI coding agents

`AGENTS.md` contains the rules for coding, testing, architecture, and pull requests.
`CLAUDE.md` and `GEMINI.md` reference it, so all agents follow the same rules.
Update `AGENTS.md` when your project's conventions change.

## Contributing

See [CONTRIBUTING.md](CONTRIBUTING.md). Record notable changes in
[CHANGELOG.md](CHANGELOG.md).

## License

This project is licensed under the [MIT License](LICENSE).
