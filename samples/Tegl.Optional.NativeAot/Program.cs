using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Tegl.Optional.Async;
using Tegl.Optional.Async.Linq;
using Tegl.Optional.Collections;
using Tegl.Optional.Linq;
using Tegl.Optional.Unsafe;

namespace Tegl.Optional.NativeAot
{
    // Uses every namespace of the library in an app published with Native AOT.
    // CI publishes and runs it; it exits with 1 if a result is not the expected one.
    internal static class Program
    {
        private static readonly int[] Numbers = [1, 2, 3];

        private static int failures;

        private static void Check(bool condition, string description)
        {
            Console.WriteLine($"{(condition ? "PASS" : "FAIL")}  {description}");
            if (!condition) failures++;
        }

        // Values come from methods so that the analyzers cannot fold the checks into constants.
        private static Option<int> Some(int value) => value;

        private static Option<int> Empty() => new None();

        private static Option<int, string> Error(string message) => message;

        [SuppressMessage("Maintainability", "CA1508:Avoid dead conditional code", Justification = "False positive: CA1508 does not model unions and reports the last case-type arm as always true, although default(Option<int, string>) matches neither arm.")]
        private static string Describe(Option<int, string> option) => option switch
        {
            int value => $"{value}",
            string message => message,
            null => "null",
        };

        private static async Task<int> Main()
        {
            Console.WriteLine($"Dynamic code supported: {RuntimeFeature.IsDynamicCodeSupported}");

            // Unions
            var some = Some(42);
            var none = Empty();
            Check((some switch { int value => value, None => -1 }) == 42, "union switch on Some");
            Check((none switch { int value => value, None => -1 }) == -1, "union switch on None");
            var error = Error("boom");
            Check(Describe(error) == "boom", "union switch on Option<T, TException>");

            // Core combinators
            Check(some.Map(x => x * 2).Filter(x => x > 50).FlatMap(x => Option.Some(x + 1)).ValueOr(0) == 85, "Map, Filter, FlatMap, ValueOr");
            Check(none.WithException("missing").Match(_ => "value", e => e) == "missing", "WithException, Match");
            Check(some.ToString() == "Some(42)" && none.ToString() == "None", "ToString");
            var sum = 0;
            foreach (var value in some)
            {
                sum += value;
            }
            Check(sum == 42, "foreach");
            Check(((string?)null).SomeNotNull() == Option.None<string>(), "SomeNotNull");

            // Unsafe
            Check(some.ValueOrFailure() == 42, "ValueOrFailure");
            Check(none.ToNullable() is null, "ToNullable");

            // LINQ and collections
            var query = from a in some from b in Option.Some(8) where a > b select a + b;
            Check(query == Option.Some(50), "LINQ query syntax");
            Check(Numbers.FirstOrNone(x => x > 1) == Option.Some(2), "FirstOrNone");
            Check(new Dictionary<string, int> { ["a"] = 1 }.GetValueOrNone("a") == Option.Some(1), "GetValueOrNone");
            Check(new[] { some, none }.Values().Sum() == 42, "Values");

            // Async
            var mapped = await Task.FromResult(some).MapAsync(x => Task.FromResult(x + 1)).ConfigureAwait(false);
            Check(mapped == Option.Some(43), "MapAsync");
            var flattened = await (from a in Task.FromResult(some) from b in Task.FromResult(Option.Some(1)) select a - b).ConfigureAwait(false);
            Check(flattened == Option.Some(41), "async LINQ query syntax");

            Console.WriteLine(failures == 0 ? "All checks passed." : $"{failures} check(s) failed.");
            return failures == 0 ? 0 : 1;
        }
    }
}
