using System;
using System.Collections.Generic;
using System.Linq;
using BlowinCleanCode.Extension;
using BlowinCleanCode.Feature.Base;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace BlowinCleanCode.Feature.CodeSmell.MagicValue
{
    public sealed class MagicValueFeatureSymbolAnalyze : FeatureSyntaxNodeAnalyzerBase<MethodDeclarationSyntax>
    {
        private static readonly MagicValueSkipCheckDescendantNodesVisitor MagicValueSkipCheckDescendantNodesVisitor =
            new MagicValueSkipCheckDescendantNodesVisitor();

        public override DiagnosticDescriptor DiagnosticDescriptor { get; } = new DiagnosticDescriptor(
            Constant.Id.MagicValue,
            title: "Expression shouldn't contain magic value",
            messageFormat: "Magic value '{0}'",
            Constant.Category.CodeSmell,
            DiagnosticSeverity.Warning,
            isEnabledByDefault: true
        );

        protected override SyntaxKind SyntaxKind => SyntaxKind.MethodDeclaration;

        protected override void Analyze(SyntaxNodeAnalysisContext context, MethodDeclarationSyntax syntax)
        {
            if (MagicValueSkipCheckDescendantNodesVisitor.Visit(syntax))
                return;

            var ignoredValues = Settings.Resolve(context).MagicValueIgnoredValues;
            foreach (var literal in Literals(syntax, context))
            {
                if (AnalyzerCommentSkipCheck.Skip(literal))
                    continue;

                if (SkipLiteral(literal, ignoredValues))
                    continue;

                ReportDiagnostic(context, literal.GetLocation(), literal.ToFullString());
            }
        }

        private static bool SkipLiteral(LiteralExpressionSyntax node, string[] ignoredValues)
        {
            switch (node.Kind())
            {
                case SyntaxKind.StringLiteralExpression:
                    return node.Parent is BinaryExpressionSyntax && !node.Parent.Kind().IsLogicalOperator();
                case SyntaxKind.NullLiteralExpression:
                    return true;
                default:
                    return IsIgnoredValue(SignedValueText(node), ignoredValues);
            }
        }

        /// <summary>
        /// The value of the literal as the user writes it in the option: a unary minus in front of the
        /// literal belongs to the value, so <c>-1</c> is "-1" and not "1".
        /// </summary>
        private static string SignedValueText(LiteralExpressionSyntax node)
        {
            var valueText = node.Token.ValueText ?? string.Empty;
            return node.Parent.IsKind(SyntaxKind.UnaryMinusExpression) ? "-" + valueText : valueText;
        }

        private static bool IsIgnoredValue(string value, string[] ignoredValues)
        {
            foreach (var ignoredValue in ignoredValues)
            {
                if (string.Equals(ignoredValue, value, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }

        private IEnumerable<LiteralExpressionSyntax> Literals(MethodDeclarationSyntax syntax, SyntaxNodeAnalysisContext syntaxNodeContext)
        {
            var literalExtractorVisitor = new MagicValueLiteralExtractorVisitor(MagicValueSkipCheckDescendantNodesVisitor, syntaxNodeContext);
            foreach (var node in syntax.DescendantNodes(n => !MagicValueSkipCheckDescendantNodesVisitor.Visit(n)))
            {
                if (!(node is CSharpSyntaxNode cSharpSyntaxNode))
                    continue;

                var literals = cSharpSyntaxNode.Accept(literalExtractorVisitor) ?? Enumerable.Empty<LiteralExpressionSyntax>();
                foreach (var literalExpressionSyntax in literals)
                    yield return literalExpressionSyntax;
            }
        }
    }
}
