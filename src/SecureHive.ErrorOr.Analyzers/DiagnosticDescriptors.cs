using Microsoft.CodeAnalysis;

namespace SecureHive.ErrorOr.Analyzers;

internal static class DiagnosticDescriptors
{
    private const string Category = "Usage";

    public static readonly DiagnosticDescriptor ResultMustBeUsed = new(
        id: "SHEO001",
        title: "ErrorOr result must be used",
        messageFormat: "The ErrorOr result returned by '{0}' must be used or explicitly discarded with '_ ='",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "ErrorOr results must be observed so failures are not silently ignored.");

    public static readonly DiagnosticDescriptor ValueMustBeGuarded = new(
        id: "SHEO002",
        title: "ErrorOr value access must be guarded",
        messageFormat: "Check '{0}.IsError' before accessing its value",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "An ErrorOr value may only be accessed on a control-flow path known to contain a successful result.");
}
