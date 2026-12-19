using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace SecureHive.ErrorOr.Analyzers.Test;

public sealed class ErrorOrUsageAnalyzerTest
{
    [Fact]
    public async Task Analyze_ReturnedResultIsIgnored_ReportsSHEO001()
    {
        // Arrange
        const string source = """
            using SecureHive.ErrorOr;

            static class Subject
            {
                static ErrorOr<int> GetResult() => 42;

                static void Execute()
                {
                    GetResult();
                }
            }
            """;

        // Act
        var diagnostic = Assert.Single(await GetAnalyzerDiagnostics(source));

        // Assert
        Assert.Equal("SHEO001", diagnostic.Id);
        Assert.Contains("GetResult", diagnostic.GetMessage());
    }

    [Fact]
    public async Task Analyze_ResultIsExplicitlyDiscarded_ReturnsNoDiagnostics()
    {
        // Arrange
        const string source = """
            using SecureHive.ErrorOr;

            static class Subject
            {
                static ErrorOr<int> GetResult() => 42;

                static void Execute()
                {
                    _ = GetResult();
                }
            }
            """;

        // Act
        var diagnostics = await GetAnalyzerDiagnostics(source);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Fact]
    public async Task Analyze_ValueAccessHasNoErrorCheck_ReportsSHEO002()
    {
        // Arrange
        const string source = """
            using SecureHive.ErrorOr;

            static class Subject
            {
                static int Read(ErrorOr<int> result) => result.Value;
            }
            """;

        // Act
        var diagnostic = Assert.Single(await GetAnalyzerDiagnostics(source));

        // Assert
        Assert.Equal("SHEO002", diagnostic.Id);
    }

    [Theory]
    [InlineData("""
        if (!result.IsError)
            return result.Value;

        return 0;
        """)]
    [InlineData("""
        if (result.IsError)
            return 0;

        return result.Value;
        """)]
    [InlineData("""
        if (result.IsError)
            return 0;
        else
            return result.Value;
        """)]
    [InlineData("""
        return result.IsError ? 0 : result.Value;
        """)]
    [InlineData("""
        return !result.IsError && result.Value > 0 ? result.Value : 0;
        """)]
    public async Task Analyze_ValueAccessIsOnKnownSuccessPath_ReturnsNoDiagnostics(string body)
    {
        // Arrange
        var source = $$"""
            using SecureHive.ErrorOr;

            static class Subject
            {
                static int Read(ErrorOr<int> result)
                {
                    {{body}}
                }
            }
            """;

        // Act
        var diagnostics = await GetAnalyzerDiagnostics(source);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Fact]
    public async Task Analyze_ResultIsReassignedAfterGuard_ReportsSHEO002()
    {
        // Arrange
        const string source = """
            using SecureHive.ErrorOr;

            static class Subject
            {
                static ErrorOr<int> GetResult() => 42;

                static int Read(ErrorOr<int> result)
                {
                    if (result.IsError)
                        return 0;

                    result = GetResult();
                    return result.Value;
                }
            }
            """;

        // Act
        var diagnostic = Assert.Single(await GetAnalyzerDiagnostics(source));

        // Assert
        Assert.Equal("SHEO002", diagnostic.Id);
    }

    [Fact]
    public async Task Analyze_ValueIsAccessedImmediately_ReportsSHEO002()
    {
        // Arrange
        const string source = """
            using SecureHive.ErrorOr;

            static class Subject
            {
                static ErrorOr<int> GetResult() => 42;

                static int Read() => GetResult().Value;
            }
            """;

        // Act
        var diagnostic = Assert.Single(await GetAnalyzerDiagnostics(source));

        // Assert
        Assert.Equal("SHEO002", diagnostic.Id);
    }

    [Fact]
    public async Task Analyze_FieldValueAccessIsGuarded_ReturnsNoDiagnostics()
    {
        // Arrange
        const string source = """
            using SecureHive.ErrorOr;

            sealed class Subject
            {
                private readonly ErrorOr<int> _result = 42;

                int Read()
                {
                    if (_result.IsError)
                        return 0;

                    return _result.Value;
                }
            }
            """;

        // Act
        var diagnostics = await GetAnalyzerDiagnostics(source);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Fact]
    public async Task Analyze_ValueAccessIsOnErrorPath_ReportsSHEO002()
    {
        // Arrange
        const string source = """
            using SecureHive.ErrorOr;

            static class Subject
            {
                static int Read(IErrorOr<int> result)
                {
                    if (result.IsError)
                        return result.Value;

                    return 0;
                }
            }
            """;

        // Act
        var diagnostic = Assert.Single(await GetAnalyzerDiagnostics(source));

        // Assert
        Assert.Equal("SHEO002", diagnostic.Id);
    }

    [Fact]
    public async Task Analyze_MultiValueResultIsIgnored_ReportsSHEO001()
    {
        // Arrange
        const string source = """
            using SecureHive.ErrorOr;

            static class Subject
            {
                static ErrorOr<int, string> GetResult() => 42;

                static void Run()
                {
                    GetResult();
                }
            }
            """;

        // Act
        var diagnostic = Assert.Single(await GetAnalyzerDiagnostics(source));

        // Assert
        Assert.Equal("SHEO001", diagnostic.Id);
    }

    [Fact]
    public async Task Analyze_UnionSwitchOnResult_ReturnsNoDiagnostics()
    {
        // Arrange
        const string source = """
            using System.Collections.Generic;
            using SecureHive.ErrorOr;

            static class Subject
            {
                static int Read(ErrorOr<int> result) =>
                    result switch
                    {
                        int value => value,
                        IReadOnlyList<Error> errors => errors.Count,
                    };
            }
            """;

        // Act
        var diagnostics = await GetAnalyzerDiagnostics(source);

        // Assert
        Assert.Empty(diagnostics);
    }

    private static async Task<ImmutableArray<Diagnostic>> GetAnalyzerDiagnostics(string source)
    {
        var syntaxTree = CSharpSyntaxTree.ParseText(
            source,
            new CSharpParseOptions(LanguageVersion.Preview));
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Select(path => MetadataReference.CreateFromFile(path))
            .Append(MetadataReference.CreateFromFile(typeof(ErrorOr<>).Assembly.Location));
        var compilation = CSharpCompilation.Create(
            assemblyName: "AnalyzerTest",
            syntaxTrees: [syntaxTree],
            references: references,
            options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        var compilerErrors = compilation.GetDiagnostics()
            .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);

        Assert.Empty(compilerErrors);

        return await compilation
            .WithAnalyzers(ImmutableArray.Create<DiagnosticAnalyzer>(new ErrorOrUsageAnalyzer()))
            .GetAnalyzerDiagnosticsAsync();
    }
}
