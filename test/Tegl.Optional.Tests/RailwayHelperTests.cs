using System.Collections;
using System.ComponentModel;
using System.Reflection;
using Tegl.Optional.Async;
using Tegl.Optional.Collections;

namespace Tegl.Optional.Tests
{
    // Tap, Try accessors, Sequence/Traverse, SomeNotNullAsync/ToOptionAsync. The async error contract of the async
    // members is covered by AsyncErrorContractTests; completed vs pending equivalence by AsyncFastPathTests.
    [TestClass]
    public class RailwayHelperTests
    {
        [TestMethod]
        public void Tap_RunsOnlyOnItsSideAndReturnsTheOption()
        {
            var log = new List<string>();
            var some = Option.Some(1);
            var none = Option.None<int>();

            Assert.AreEqual(some, some.Tap(x => log.Add($"some {x}")).TapNone(() => log.Add("none")));
            Assert.AreEqual(none, none.Tap(x => log.Add($"some {x}")).TapNone(() => log.Add("none")));

            var eSome = Option.Some<int, string>(2);
            var eNone = Option.None<int, string>("e");
            Assert.AreEqual(eSome, eSome.Tap(x => log.Add($"some {x}")).TapException(e => log.Add($"error {e}")));
            Assert.AreEqual(eNone, eNone.Tap(x => log.Add($"some {x}")).TapException(e => log.Add($"error {e}")));

            Assert.AreEqual("some 1, none, some 2, error e", string.Join(", ", log));
            Assert.ThrowsExactly<ArgumentNullException>(() => some.Tap((Action<int>)null!));
            Assert.ThrowsExactly<ArgumentNullException>(() => eSome.TapException((Action<string>)null!));
        }

        [TestMethod]
        public async Task TapAsync_AwaitsTheActionBeforeReturningTheOption()
        {
            var log = new List<string>();
            async Task Record(string entry)
            {
                await Task.Yield();
                log.Add(entry);
            }

            Assert.AreEqual(Option.Some(1), await Option.Some(1).TapAsync(x => Record($"some {x}")).ConfigureAwait(false));
            Assert.AreEqual(Option.None<int>(), await Option.None<int>().TapNoneAsync(() => Record("none")).ConfigureAwait(false));
            Assert.AreEqual(Option.Some(3), await Task.FromResult(Option.Some(3)).TapAsync(x => Record($"task {x}")).ConfigureAwait(false));
            var eNone = Option.None<int, string>("e");
            Assert.AreEqual(eNone, await Task.FromResult(eNone).TapExceptionAsync(e => Record($"error {e}")).ConfigureAwait(false));

            Assert.AreEqual("some 1, none, task 3, error e", string.Join(", ", log));
        }

        // An async lambda passed to the synchronous Tap would be dropped; it binds to an [Obsolete(error: true)] overload
        // instead (spike S10), which is hidden from IntelliSense.
        [TestMethod]
        public void TaskReturningTapOverloads_AreCompileErrors()
        {
            (Type Type, string Name, Type Parameter)[] traps =
            [
                (typeof(Option<int>), nameof(Option<int>.Tap), typeof(Func<int, Task>)),
                (typeof(Option<int>), nameof(Option<int>.TapNone), typeof(Func<Task>)),
                (typeof(Option<int, string>), nameof(Option<int, string>.Tap), typeof(Func<int, Task>)),
                (typeof(Option<int, string>), nameof(Option<int, string>.TapException), typeof(Func<string, Task>)),
            ];
            foreach (var (type, name, parameter) in traps)
            {
                var method = type.GetMethod(name, [parameter]);
                Assert.IsNotNull(method, $"{type.Name}.{name}({parameter.Name})");
                Assert.IsTrue(method.GetCustomAttribute<ObsoleteAttribute>()?.IsError, $"{name} must be an obsolete error");
                Assert.AreEqual(EditorBrowsableState.Never, method.GetCustomAttribute<EditorBrowsableAttribute>()?.State, $"{name} must be hidden");
            }
        }

        [TestMethod]
        public void TryAccessors_UseOptionSemantics()
        {
            Assert.IsTrue(Option.Some(5).TryGetValue(out var value));
            Assert.AreEqual(5, value);
            Assert.IsFalse(Option.None<int>().TryGetValue(out _));
            Assert.IsTrue(Option.Some<string?>(null).TryGetValue(out var nullValue), "Some(null) has a value");
            Assert.IsNull(nullValue);

            var eSome = Option.Some<string, string>("value");
            var eNone = Option.None<string, string>("error");
            Assert.IsTrue(eSome.TryGetValue(out var v) && v == "value");
            Assert.IsFalse(eSome.TryGetException(out _));
            Assert.IsFalse(eNone.TryGetValue(out _));
            Assert.IsTrue(eNone.TryGetException(out var e) && e == "error");
            Assert.IsTrue(Option.None<int, string?>(null).TryGetException(out var nullError), "None(null) has an exceptional value");
            Assert.IsNull(nullError);
        }

        // Known limitation (spike S11, Roslyn main 2026-12-09): C# unions are unions of types, so when T and TException
        // are the same type a type pattern cannot tell the cases apart, and the switch throws on the exceptional case.
        // Match and TryGetException work. This test notices a future compiler or library change.
        [TestMethod]
        public void UnionSwitch_WithTheSameValueAndExceptionType_ThrowsOnTheExceptionalCase()
        {
            var some = Option.Some<string, string>("value");
            var none = Option.None<string, string>("error");

            Assert.AreEqual("value", Describe(some));
            Assert.ThrowsExactly<System.Runtime.CompilerServices.SwitchExpressionException>(() => Describe(none));
            Assert.AreEqual("error", none.Match(v => v, e => e));

            static string Describe(Option<string, string> option) => option switch { string s => s };
        }

        // The related case: TException is a base type of T.
        [TestMethod]
        public void UnionSwitch_WithAnExceptionTypeDerivedFromTheValueType_MatchesBothCases()
        {
            var some = Option.Some<string, object>("value");
            var none = Option.None<string, object>(42);

            Assert.AreEqual("value value", Describe(some));
            Assert.AreEqual("error 42", Describe(none));

            static string Describe(Option<string, object> option) => option switch { string s => $"value {s}", object o => $"error {o}" };
        }

        [TestMethod]
        public void Sequence_CollectsTheValuesOrReturnsTheFirstError()
        {
            Option<int>[] all = [1, 2, 3];
            Assert.AreEqual("1 2 3", Values(all.Sequence()));
            Assert.AreEqual("1 2 3", Values(all.ToList().Sequence()));
            Assert.AreEqual("1 2 3", Values(all.Select(x => x).Sequence()));
            Assert.IsFalse(new[] { Option.Some(1), Option.None<int>() }.Sequence().HasValue);
            Assert.AreEqual("", Values(Array.Empty<Option<int>>().Sequence()));

            Option<int, string>[] mixed = [Option.Some<int, string>(1), Option.None<int, string>("first"), Option.None<int, string>("second")];
            Assert.AreEqual("first", mixed.Sequence().Match(_ => "", e => e));
            Assert.AreEqual("first", mixed.Select(x => x).Sequence().Match(_ => "", e => e));
            Option<int, string>[] fine = [Option.Some<int, string>(4), Option.Some<int, string>(5)];
            Assert.AreEqual("4 5", fine.Sequence().Match(v => string.Join(" ", v), e => e));

            static string Values(Option<IReadOnlyList<int>> option) => option.Match(v => string.Join(" ", v), () => "none");
        }

        [TestMethod]
        public void Traverse_StopsEnumeratingAtTheFirstError()
        {
            var source = new CountingSequence(10);
            var result = source.Traverse(x => x < 3 ? Option.Some<int, string>(x * 10) : Option.None<int, string>($"bad {x}"));

            Assert.AreEqual("bad 3", result.Match(_ => "", e => e));
            Assert.AreEqual(4, source.Yielded, "elements after the first error are not enumerated");

            int[] two = [1, 2];
            var ok = two.Traverse(x => Option.Some(x + 1));
            Assert.AreEqual("2 3", ok.Match(v => string.Join(" ", v), () => "none"));
        }

        [TestMethod]
        public async Task TraverseAsync_CallsTheSelectorSequentiallyAndStopsAtTheFirstError()
        {
            var started = new List<int>();
            async Task<Option<int, string>> Check(int x)
            {
                started.Add(x);
                await Task.Yield();
                return x < 3 ? Option.Some<int, string>(x) : Option.None<int, string>($"bad {x}");
            }

            var result = await Enumerable.Range(1, 10).TraverseAsync(Check).ConfigureAwait(false);
            Assert.AreEqual("bad 3", result.Match(_ => "", e => e));
            Assert.AreEqual("1 2 3", string.Join(" ", started), "the selector is not called after the first error");

            int[] two = [1, 2];
            var ok = await two.TraverseAsync(x => Task.FromResult(Option.Some(x * 2))).ConfigureAwait(false);
            Assert.AreEqual("2 4", ok.Match(v => string.Join(" ", v), () => "none"));
        }

        [TestMethod]
        public async Task SomeNotNullAsync_And_ToOptionAsync_AwaitTheLookup()
        {
            Assert.AreEqual(Option.Some("found"), await Task.FromResult<string?>("found").SomeNotNullAsync().ConfigureAwait(false));
            Assert.AreEqual(Option.None<string>(), await Task.FromResult<string?>(null).SomeNotNullAsync().ConfigureAwait(false));
            Assert.AreEqual(Option.None<string, string>("missing"), await Task.FromResult<string?>(null).SomeNotNullAsync("missing").ConfigureAwait(false));
            Assert.AreEqual(Option.Some("found"), await ValueTask.FromResult<string?>("found").SomeNotNullAsync().ConfigureAwait(false));
            Assert.AreEqual(Option.None<string, string>("missing"), await new ValueTask<string?>(Pending<string?>(null)).SomeNotNullAsync("missing").ConfigureAwait(false));

            Assert.AreEqual(Option.Some(7), await Task.FromResult<int?>(7).ToOptionAsync().ConfigureAwait(false));
            Assert.AreEqual(Option.None<int>(), await Pending<int?>(null).ToOptionAsync().ConfigureAwait(false));
            Assert.AreEqual(Option.None<int, string>("missing"), await ValueTask.FromResult<int?>(null).ToOptionAsync("missing").ConfigureAwait(false));
            Assert.AreEqual(Option.Some<int, string>(7), await new ValueTask<int?>(Pending<int?>(7)).ToOptionAsync("missing").ConfigureAwait(false));

            static async Task<T> Pending<T>(T value)
            {
                await Task.Yield();
                return value;
            }
        }

        // An enumerable that is not a collection (no span, no count) and counts the elements it yields.
        private sealed class CountingSequence(int count) : IEnumerable<int>
        {
            public int Yielded { get; private set; }

            public IEnumerator<int> GetEnumerator()
            {
                for (var i = 0; i < count; i++)
                {
                    Yielded++;
                    yield return i;
                }
            }

            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }
    }
}
