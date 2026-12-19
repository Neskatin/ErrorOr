using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace SecureHive.ErrorOr.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ErrorOrUsageAnalyzer : DiagnosticAnalyzer
{
    private const string ErrorOrMetadataName = "SecureHive.ErrorOr.ErrorOr`1";
    private const string ErrorOrInterfaceMetadataName = "SecureHive.ErrorOr.IErrorOr";

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(
            DiagnosticDescriptors.ResultMustBeUsed,
            DiagnosticDescriptors.ValueMustBeGuarded);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();

        context.RegisterCompilationStartAction(startContext =>
        {
            var errorOrType = startContext.Compilation.GetTypeByMetadataName(ErrorOrMetadataName);
            var errorOrInterface = startContext.Compilation.GetTypeByMetadataName(ErrorOrInterfaceMetadataName);

            if (errorOrType is null || errorOrInterface is null)
                return;

            startContext.RegisterOperationAction(
                operationContext => AnalyzeExpressionStatement(
                    operationContext,
                    errorOrType,
                    errorOrInterface),
                OperationKind.ExpressionStatement);

            startContext.RegisterOperationAction(
                operationContext => AnalyzeValueAccess(
                    operationContext,
                    errorOrType,
                    errorOrInterface),
                OperationKind.PropertyReference);
        });
    }

    private static void AnalyzeExpressionStatement(
        OperationAnalysisContext context,
        INamedTypeSymbol errorOrType,
        INamedTypeSymbol errorOrInterface)
    {
        var expressionStatement = (IExpressionStatementOperation)context.Operation;
        var operation = Unwrap(expressionStatement.Operation);

        if (operation is IAssignmentOperation)
            return;

        if (!IsErrorOr(operation.Type, errorOrType, errorOrInterface))
            return;

        var returnedMember = operation switch
        {
            IInvocationOperation invocation => invocation.TargetMethod.Name,
            IPropertyReferenceOperation property => property.Property.Name,
            _ => "expression",
        };

        context.ReportDiagnostic(
            Diagnostic.Create(
                DiagnosticDescriptors.ResultMustBeUsed,
                operation.Syntax.GetLocation(),
                returnedMember));
    }

    private static void AnalyzeValueAccess(
        OperationAnalysisContext context,
        INamedTypeSymbol errorOrType,
        INamedTypeSymbol errorOrInterface)
    {
        var propertyReference = (IPropertyReferenceOperation)context.Operation;

        if (propertyReference.Property.Name != "Value" ||
            !IsErrorOr(propertyReference.Instance?.Type, errorOrType, errorOrInterface))
        {
            return;
        }

        var receiver = Unwrap(propertyReference.Instance);

        if (receiver is not ILocalReferenceOperation and
            not IParameterReferenceOperation and
            not IFieldReferenceOperation and
            not IPropertyReferenceOperation)
        {
            ReportUnguardedValue(context, propertyReference, propertyReference.Instance?.Syntax.ToString() ?? "result");
            return;
        }

        ISymbol? receiverSymbol = receiver switch
        {
            ILocalReferenceOperation local => local.Local,
            IParameterReferenceOperation parameter => parameter.Parameter,
            IFieldReferenceOperation field => field.Field,
            IPropertyReferenceOperation property => property.Property,
            _ => null,
        };

        if (receiverSymbol is null ||
            !IsKnownSuccess(
                propertyReference.Syntax,
                receiverSymbol,
                context.Operation.SemanticModel!,
                context.CancellationToken))
        {
            ReportUnguardedValue(context, propertyReference, receiver.Syntax.ToString());
        }
    }

    private static void ReportUnguardedValue(
        OperationAnalysisContext context,
        IPropertyReferenceOperation propertyReference,
        string receiver)
    {
        context.ReportDiagnostic(
            Diagnostic.Create(
                DiagnosticDescriptors.ValueMustBeGuarded,
                propertyReference.Syntax.GetLocation(),
                receiver));
    }

    private static bool IsKnownSuccess(
        SyntaxNode access,
        ISymbol receiver,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        for (var current = access; current.Parent is not null; current = current.Parent)
        {
            if (current.Parent is IfStatementSyntax ifStatement)
            {
                if (ifStatement.Statement.Span.Contains(access.Span) &&
                    ConditionImpliesState(
                        ifStatement.Condition,
                        expectedValue: true,
                        receiver,
                        semanticModel,
                        cancellationToken) == ResultState.Success &&
                    !HasWriteBetween(ifStatement.Condition, access, receiver, semanticModel, cancellationToken))
                {
                    return true;
                }

                if (ifStatement.Else?.Statement.Span.Contains(access.Span) == true &&
                    ConditionImpliesState(
                        ifStatement.Condition,
                        expectedValue: false,
                        receiver,
                        semanticModel,
                        cancellationToken) == ResultState.Success &&
                    !HasWriteBetween(ifStatement.Condition, access, receiver, semanticModel, cancellationToken))
                {
                    return true;
                }
            }

            if (current.Parent is ConditionalExpressionSyntax conditional)
            {
                var expectedValue = conditional.WhenTrue.Span.Contains(access.Span);

                if ((expectedValue || conditional.WhenFalse.Span.Contains(access.Span)) &&
                    ConditionImpliesState(
                        conditional.Condition,
                        expectedValue,
                        receiver,
                        semanticModel,
                        cancellationToken) == ResultState.Success &&
                    !HasWriteBetween(conditional.Condition, access, receiver, semanticModel, cancellationToken))
                {
                    return true;
                }
            }

            if (current.Parent is BinaryExpressionSyntax binary &&
                binary.Right.Span.Contains(access.Span))
            {
                var expectedValue = binary.IsKind(SyntaxKind.LogicalAndExpression)
                    ? true
                    : binary.IsKind(SyntaxKind.LogicalOrExpression)
                        ? false
                        : (bool?)null;

                if (expectedValue.HasValue &&
                    ConditionImpliesState(
                        binary.Left,
                        expectedValue.Value,
                        receiver,
                        semanticModel,
                        cancellationToken) == ResultState.Success &&
                    !HasWriteBetween(binary.Left, access, receiver, semanticModel, cancellationToken))
                {
                    return true;
                }
            }

            if (current.Parent is BlockSyntax block &&
                HasPrecedingSuccessGuard(
                    current,
                    block,
                    receiver,
                    semanticModel,
                    cancellationToken))
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasPrecedingSuccessGuard(
        SyntaxNode nodeInBlock,
        BlockSyntax block,
        ISymbol receiver,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        var containingStatement = nodeInBlock as StatementSyntax ??
                                  nodeInBlock.AncestorsAndSelf()
                                      .OfType<StatementSyntax>()
                                      .FirstOrDefault(statement => statement.Parent == block);

        if (containingStatement is null)
            return false;

        var statementIndex = block.Statements.IndexOf(containingStatement);

        for (var index = statementIndex - 1; index >= 0; index--)
        {
            var statement = block.Statements[index];

            if (WritesReceiver(statement, receiver, semanticModel, cancellationToken))
                return false;

            if (statement is not IfStatementSyntax guard)
                continue;

            var trueState = ConditionImpliesState(
                guard.Condition,
                expectedValue: true,
                receiver,
                semanticModel,
                cancellationToken);
            var falseState = ConditionImpliesState(
                guard.Condition,
                expectedValue: false,
                receiver,
                semanticModel,
                cancellationToken);

            if ((trueState == ResultState.Error &&
                 DoesNotCompleteNormally(guard.Statement, semanticModel)) ||
                (falseState == ResultState.Error &&
                 guard.Else is not null &&
                 DoesNotCompleteNormally(guard.Else.Statement, semanticModel)))
            {
                return true;
            }
        }

        return false;
    }

    private static bool DoesNotCompleteNormally(StatementSyntax statement, SemanticModel semanticModel) =>
        semanticModel.AnalyzeControlFlow(statement)?.EndPointIsReachable == false;

    private static ResultState ConditionImpliesState(
        ExpressionSyntax condition,
        bool expectedValue,
        ISymbol receiver,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        condition = StripParentheses(condition);

        if (condition is PrefixUnaryExpressionSyntax unary &&
            unary.IsKind(SyntaxKind.LogicalNotExpression))
        {
            return ConditionImpliesState(
                unary.Operand,
                !expectedValue,
                receiver,
                semanticModel,
                cancellationToken);
        }

        if (condition is BinaryExpressionSyntax logicalBinary)
        {
            var requiredOperandValue =
                logicalBinary.IsKind(SyntaxKind.LogicalAndExpression) && expectedValue
                    ? true
                    : logicalBinary.IsKind(SyntaxKind.LogicalOrExpression) && !expectedValue
                        ? false
                        : (bool?)null;

            if (requiredOperandValue.HasValue)
            {
                var leftState = ConditionImpliesState(
                    logicalBinary.Left,
                    requiredOperandValue.Value,
                    receiver,
                    semanticModel,
                    cancellationToken);
                var rightState = ConditionImpliesState(
                    logicalBinary.Right,
                    requiredOperandValue.Value,
                    receiver,
                    semanticModel,
                    cancellationToken);

                if (leftState == ResultState.Success || rightState == ResultState.Success)
                    return ResultState.Success;

                if (leftState == ResultState.Error || rightState == ResultState.Error)
                    return ResultState.Error;
            }
        }

        if (condition is MemberAccessExpressionSyntax { Name.Identifier.ValueText: "IsError" } memberAccess &&
            SymbolEqualityComparer.Default.Equals(
                semanticModel.GetSymbolInfo(memberAccess.Expression, cancellationToken).Symbol,
                receiver))
        {
            return expectedValue ? ResultState.Error : ResultState.Success;
        }

        if (condition is BinaryExpressionSyntax binary &&
            (binary.IsKind(SyntaxKind.EqualsExpression) ||
             binary.IsKind(SyntaxKind.NotEqualsExpression)) &&
            TryGetBooleanConstant(binary.Right, semanticModel, cancellationToken, out var rightValue))
        {
            var leftExpected = binary.IsKind(SyntaxKind.EqualsExpression)
                ? expectedValue == rightValue
                : expectedValue != rightValue;

            return ConditionImpliesState(
                binary.Left,
                leftExpected,
                receiver,
                semanticModel,
                cancellationToken);
        }

        if (condition is IsPatternExpressionSyntax isPattern &&
            TryGetBooleanConstant(isPattern.Pattern, semanticModel, cancellationToken, out var patternValue))
        {
            return ConditionImpliesState(
                isPattern.Expression,
                expectedValue == patternValue,
                receiver,
                semanticModel,
                cancellationToken);
        }

        return ResultState.Unknown;
    }

    private static bool HasWriteBetween(
        SyntaxNode start,
        SyntaxNode end,
        ISymbol receiver,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        var commonParent = start.AncestorsAndSelf()
            .FirstOrDefault(ancestor => ancestor.Span.Contains(end.Span));

        return commonParent is not null &&
               commonParent.DescendantNodes()
                   .Where(node => node.SpanStart > start.Span.End && node.Span.End <= end.SpanStart)
                   .Any(node => WritesReceiver(node, receiver, semanticModel, cancellationToken));
    }

    private static bool WritesReceiver(
        SyntaxNode node,
        ISymbol receiver,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        foreach (var assignment in node.DescendantNodesAndSelf().OfType<AssignmentExpressionSyntax>())
        {
            if (SymbolEqualityComparer.Default.Equals(
                    semanticModel.GetSymbolInfo(assignment.Left, cancellationToken).Symbol,
                    receiver))
            {
                return true;
            }
        }

        foreach (var argument in node.DescendantNodesAndSelf().OfType<ArgumentSyntax>())
        {
            if (argument.RefKindKeyword.IsKind(SyntaxKind.RefKeyword) ||
                argument.RefKindKeyword.IsKind(SyntaxKind.OutKeyword))
            {
                if (SymbolEqualityComparer.Default.Equals(
                        semanticModel.GetSymbolInfo(argument.Expression, cancellationToken).Symbol,
                        receiver))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static ExpressionSyntax StripParentheses(ExpressionSyntax expression)
    {
        while (expression is ParenthesizedExpressionSyntax parenthesized)
            expression = parenthesized.Expression;

        return expression;
    }

    private static bool TryGetBooleanConstant(
        SyntaxNode syntax,
        SemanticModel semanticModel,
        CancellationToken cancellationToken,
        out bool value)
    {
        var constant = semanticModel.GetConstantValue(syntax, cancellationToken);

        if (constant is { HasValue: true, Value: bool boolValue })
        {
            value = boolValue;
            return true;
        }

        value = false;
        return false;
    }

    private static IOperation Unwrap(IOperation? operation)
    {
        while (operation is IConversionOperation conversion)
            operation = conversion.Operand;

        return operation!;
    }

    private static bool IsErrorOr(
        ITypeSymbol? type,
        INamedTypeSymbol errorOrType,
        INamedTypeSymbol errorOrInterface)
    {
        if (type is not INamedTypeSymbol namedType)
            return false;

        if (SymbolEqualityComparer.Default.Equals(namedType.OriginalDefinition, errorOrType) ||
            SymbolEqualityComparer.Default.Equals(namedType.OriginalDefinition, errorOrInterface))
        {
            return true;
        }

        return namedType.AllInterfaces.Any(
            interfaceType =>
                SymbolEqualityComparer.Default.Equals(
                    interfaceType.OriginalDefinition,
                    errorOrInterface));
    }

    private enum ResultState
    {
        Unknown,
        Success,
        Error,
    }
}
