using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using BlowinCleanCode.Extension;
using BlowinCleanCode.Extension.SymbolExtension;
using BlowinCleanCode.Extension.SyntaxExtension;
using BlowinCleanCode.Feature.Base;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace BlowinCleanCode.Feature.CodeSmell
{
    public sealed class MiddleManFeatureAnalyze : TypeDeclarationSyntaxNodeAnalyzerBase
    {
        public override DiagnosticDescriptor DiagnosticDescriptor { get; } = new DiagnosticDescriptor(Constant.Id.MiddleMan,
            title: "Type performs only one action, delegating work to another type",
            messageFormat: "'{0}' performs only one action, delegating work to '{1}'. " +
                           "If your class is an adapter, then specify this at the end of the type.",
            Constant.Category.CodeSmell,
            DiagnosticSeverity.Warning,
            isEnabledByDefault: true);

        protected override void Analyze(SyntaxNodeAnalysisContext context, TypeDeclarationSyntax syntaxNode)
        {
            if (Skip(context, syntaxNode, out var namedTypeSymbol, out var fieldSymbol))
                return;

            var methods = namedTypeSymbol.Methods(false)
                .AsSyntax<MethodDeclarationSyntax>()
                .ToImmutableArray();

            if (!AllMethodsUseOneFieldWithSingleCall(methods, fieldSymbol, context))
                return;

            ReportDiagnostic(context, syntaxNode.Identifier.GetLocation(), syntaxNode.TypeName(), fieldSymbol.Name);
        }

        private static bool Skip(SyntaxNodeAnalysisContext context, TypeDeclarationSyntax syntaxNode,
            out INamedTypeSymbol namedTypeSymbol,
            out IFieldSymbol fieldSymbol)
        {
            fieldSymbol = default;
            if (!context.ContainingSymbol.Is(out namedTypeSymbol) || syntaxNode.TypeName().EndsWith("Adapter"))
                return true;

            if (namedTypeSymbol.IsStatic)
                return true;

            var pair = namedTypeSymbol.Fields().Where(e => !e.IsConst).FirstPairOrDefault();
            if (pair == null)
                return true;

            var (first, second) = pair.Value;
            if (second != null)
                return true;

            fieldSymbol = first;
            return false;
        }

        private static bool AllMethodsUseOneFieldWithSingleCall(ImmutableArray<MethodDeclarationSyntax> methods, ISymbol typeField,
            SyntaxNodeAnalysisContext context)
        {
            var hasAnyCall = false;

            foreach (var methodDeclarationSyntax in methods)
            {
                var firstPairOrDefault = methodDeclarationSyntax.GetBodyChildNodes().FirstPairOrDefault();
                if (firstPairOrDefault == null)
                    continue;

                var (firstNode, second) = firstPairOrDefault.Value;
                // more than 2 item
                if (second != null)
                    return false;

                if (firstNode is ReturnStatementSyntax returnStatementSyntax)
                    firstNode = returnStatementSyntax.Expression;

                if (firstNode == null)
                    continue;

                if (!IsAdapterCall(firstNode, typeField, SemanticModelOf(methodDeclarationSyntax, context), context.CancellationToken))
                    return false;

                hasAnyCall = true;
            }

            return hasAnyCall;
        }

        /// <summary>
        /// The semantic model of the file that declares <paramref name="method"/>. A method of a partial
        /// type can be declared in another file than the analyzed type declaration, and the semantic
        /// model of the context only knows the nodes of its own file.
        /// </summary>
        private static SemanticModel SemanticModelOf(MethodDeclarationSyntax method, SyntaxNodeAnalysisContext context)
        {
            var semanticModel = context.SemanticModel;
            if (method.SyntaxTree == semanticModel.SyntaxTree)
                return semanticModel;

            return semanticModel.Compilation.GetSemanticModel(method.SyntaxTree);
        }

        private static bool IsAdapterCall(SyntaxNode node, ISymbol typeField, SemanticModel semanticModel, CancellationToken cancellationToken)
        {
            // if not simple call, like this: obj.Run();
            if (!node.Is<InvocationExpressionSyntax>(out var invocationExpressionSyntax) ||
                !invocationExpressionSyntax.Expression.Is<MemberAccessExpressionSyntax>(out var memberAccessExpressionSyntax) ||
                !memberAccessExpressionSyntax.Expression.Is<IdentifierNameSyntax>(out var identifierNameSyntax))
            {
                return false;
            }

            var field = semanticModel.GetSymbolInfo(identifierNameSyntax, cancellationToken).Symbol;
            if (field == null)
                return false;

            return SymbolEqualityComparer.Default.Equals(field, typeField);
        }
    }
}