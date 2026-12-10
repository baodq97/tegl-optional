using System.Collections.Immutable;
using System.IO;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Tegl.Optional.Analyzers;

namespace Tegl.Optional.Tests.Analyzers
{
    // TEGLOPT001 on snippets compiled against the runtime and Tegl.Optional. A line marked "// expect" must be reported,
    // every other line must not.
    [TestClass]
    public class UnusedOptionAnalyzerTests
    {
        private static readonly MetadataReference[] References = [.. ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Select(path => MetadataReference.CreateFromFile(path))
            .Append(MetadataReference.CreateFromFile(typeof(Option).Assembly.Location))];

        private static async Task AssertReportedLines(string source)
        {
            var compilation = CSharpCompilation.Create(
                "Snippet",
                [CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(LanguageVersion.Preview))],
                References,
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));

            var errors = compilation.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).ToArray();
            Assert.IsEmpty(errors, string.Join(Environment.NewLine, errors.Select(e => e.ToString())));

            var diagnostics = await compilation
                .WithAnalyzers(ImmutableArray.Create<DiagnosticAnalyzer>(new UnusedOptionAnalyzer()))
                .GetAnalyzerDiagnosticsAsync()
                .ConfigureAwait(false);
            var reported = diagnostics
                .Where(d => d.Id == UnusedOptionAnalyzer.DiagnosticId)
                .Select(d => d.Location.GetLineSpan().StartLinePosition.Line + 1)
                .Order()
                .ToArray();
            var expected = source.Split('\n')
                .Select((line, index) => (line, number: index + 1))
                .Where(l => l.line.TrimEnd().EndsWith("// expect", StringComparison.Ordinal))
                .Select(l => l.number)
                .ToArray();

            CollectionAssert.AreEqual(expected, reported, $"expected lines {string.Join(", ", expected)}, reported {string.Join(", ", reported)}");
        }

        [TestMethod]
        public Task ReportsEveryDroppedOption() => AssertReportedLines("""
            using System;
            using System.Threading.Tasks;
            using Tegl.Optional;
            using Tegl.Optional.Async;

            public sealed class Handler
            {
                public Option<int, string> Handle() => 1;
                public Option<int> Find() => Option.None<int>();
                public Task<Option<int, string>> HandleAsync() => Task.FromResult<Option<int, string>>(1);
                public ValueTask<Option<int, string>> HandleValueAsync() => new(1);
            }

            public static class Cases
            {
                public static async Task Run(Handler h, Handler? maybe)
                {
                    h.Handle(); // expect
                    h.Find(); // expect
                    await h.HandleAsync(); // expect
                    await h.HandleAsync().ConfigureAwait(false); // expect
                    await h.HandleValueAsync(); // expect
                    #pragma warning disable CS4014
                    h.HandleAsync(); // expect
                    #pragma warning restore CS4014
                    maybe?.HandleAsync(); // expect
                    h.Handle().Tap(x => Console.WriteLine(x)); // expect
                    await h.HandleAsync().TapAsync(x => Console.WriteLine(x)); // expect
                    Action drop = () => h.Handle(); // expect
                    drop();
                }
            }
            """);

        [TestMethod]
        public Task IgnoresHandledAndDiscardedResults() => AssertReportedLines("""
            using System;
            using System.Threading.Tasks;
            using Tegl.Optional;

            public sealed class Handler
            {
                public Option<int, string> Handle() => 1;
                public Task<Option<int, string>> HandleAsync() => Task.FromResult<Option<int, string>>(1);
                public int Count() => 1;
                public Task WorkAsync() => Task.CompletedTask;
                public Task<int> CountAsync() => Task.FromResult(1);
            }

            public static class Cases
            {
                public static async Task Run(Handler h)
                {
                    _ = h.Handle();
                    _ = await h.HandleAsync();
                    var kept = h.Handle();
                    if (h.Handle().HasValue) { }
                    h.Count();
                    await h.WorkAsync();
                    await h.CountAsync();
                    Func<Option<int, string>> keep = () => h.Handle();
                    Console.WriteLine(kept);
                    Console.WriteLine(keep);
                }
            }
            """);

        [TestMethod]
        public Task IsSilentWithoutTeglOptional() => AssertReportedLines("""
            public static class Cases
            {
                static int Count() => 1;
                public static void Run() => Count();
            }
            """);
    }
}
