using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace Tegl.Optional.Analyzers
{
    /// <summary>
    /// TEGLOPT001: reports a statement that computes an <c>Option&lt;T&gt;</c>, an <c>Option&lt;T, TException&gt;</c>, or a
    /// <c>Task</c>/<c>ValueTask</c> of one, and drops it. A dropped <c>Option&lt;T, TException&gt;</c> loses its error.
    /// </summary>
    /// <remarks>
    /// Keyed on the type, not on method names: an invocation, an awaited result and a conditional access all count, and so
    /// does a lambda converted to <c>Action</c>. An explicit discard (<c>_ = F();</c>) is an assignment, so it never matches.
    /// </remarks>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class UnusedOptionAnalyzer : DiagnosticAnalyzer
    {
        /// <summary>The diagnostic ID.</summary>
        public const string DiagnosticId = "TEGLOPT001";

        private static readonly DiagnosticDescriptor Rule = new(
            DiagnosticId,
            title: "Option result is ignored",
            messageFormat: "The {0} returned here is ignored; handle it, or discard it explicitly with '_ ='",
            category: "Usage",
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: "An ignored Option<T, TException> loses its error, and an ignored Option<T> its absence. Handle the result, or write '_ =' to drop it on purpose.",
            helpLinkUri: "https://github.com/baodq97/tegl-optional#analyzers");

        /// <inheritdoc/>
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

        /// <inheritdoc/>
        public override void Initialize(AnalysisContext context)
        {
            if (context is null) throw new System.ArgumentNullException(nameof(context));

            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterCompilationStartAction(static start =>
            {
                var types = new OptionTypes(start.Compilation);
                if (!types.Present) return; // the compilation doesn't use Tegl.Optional

                start.RegisterOperationAction(ctx => Analyze(ctx, types), OperationKind.ExpressionStatement);
            });
        }

        private static void Analyze(OperationAnalysisContext context, OptionTypes types)
        {
            var statement = (IExpressionStatementOperation)context.Operation;
            var dropped = statement.Operation switch
            {
                IAwaitOperation awaited => awaited.Type,                     // await F();
                IInvocationOperation invocation => invocation.Type,          // F(); or an un-awaited G();
                IConditionalAccessOperation access => access.WhenNotNull.Type, // obj?.F();
                _ => null,
            };

            if (types.Describe(dropped) is { } description)
            {
                context.ReportDiagnostic(Diagnostic.Create(Rule, statement.Syntax.GetLocation(), description));
            }
        }

        private sealed class OptionTypes(Compilation compilation)
        {
            private readonly INamedTypeSymbol? option = compilation.GetTypeByMetadataName("Tegl.Optional.Option`1");
            private readonly INamedTypeSymbol? either = compilation.GetTypeByMetadataName("Tegl.Optional.Option`2");
            private readonly INamedTypeSymbol? task = compilation.GetTypeByMetadataName("System.Threading.Tasks.Task`1");
            private readonly INamedTypeSymbol? valueTask = compilation.GetTypeByMetadataName("System.Threading.Tasks.ValueTask`1");

            public bool Present => option is not null || either is not null;

            // "option", "task of an option", or null when the type is neither.
            public string? Describe(ITypeSymbol? type)
            {
                if (type is not INamedTypeSymbol named) return null;
                if (IsOption(named)) return "option";
                return named.TypeArguments.Length == 1
                    && (Same(named.OriginalDefinition, task) || Same(named.OriginalDefinition, valueTask))
                    && named.TypeArguments[0] is INamedTypeSymbol result
                    && IsOption(result)
                    ? "task of an option"
                    : null;
            }

            private bool IsOption(INamedTypeSymbol type) =>
                Same(type.OriginalDefinition, option) || Same(type.OriginalDefinition, either);

            private static bool Same(ISymbol? a, ISymbol? b) => SymbolEqualityComparer.Default.Equals(a, b);
        }
    }
}
