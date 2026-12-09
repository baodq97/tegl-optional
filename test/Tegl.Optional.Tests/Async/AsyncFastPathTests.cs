using System.Collections.Concurrent;
using Tegl.Optional.Async.Linq;

namespace Tegl.Optional.Async.Tests
{
    // The synchronous fast paths (completed inputs) must produce exactly what the async paths (pending inputs) produce.
    [TestClass]
    public class AsyncFastPathTests
    {
        private static readonly Func<int, int> Twice = x => x * 2;
        private static readonly Func<int, bool> Even = x => x % 2 == 0;
        private static readonly Func<int, Option<int>> Half = x => x % 2 == 0 ? Option.Some(x / 2) : Option.None<int>();
        private static readonly Func<int, Option<int, string>> EHalf = x => x % 2 == 0 ? Option.Some<int, string>(x / 2) : Option.None<int, string>("odd");

        [TestMethod]
        public async Task CompletedAndPendingInputs_GiveTheSameResults()
        {
            var completed = await Results(new TaskSource(pending: false)).ConfigureAwait(false);
            var pending = await Results(new TaskSource(pending: true)).ConfigureAwait(false);

            Assert.HasCount(completed.Count, pending);
            for (var i = 0; i < completed.Count; i++)
            {
                Assert.AreEqual(completed[i].Name, pending[i].Name);
                Assert.AreEqual(completed[i].Result, pending[i].Result, completed[i].Name);
            }
        }

        [TestMethod]
        public void UnchangedOptions_ReuseTheReceiverTask()
        {
            var some = Task.FromResult(Option.Some(4));
            var none = Task.FromResult(Option.None<int>());
            Assert.AreSame(some, some.FilterAsync(Even));
            Assert.AreSame(none, none.FilterAsync(Even));
            Assert.AreSame(some, some.NotNullAsync());
            Assert.AreSame(some, some.OrAsync(() => 0));
            Assert.AreSame(some, some.OrAsync(() => Task.FromResult(0)));
            Assert.AreSame(some, some.ElseAsync(() => Option.None<int>()));
            Assert.AreSame(some, some.ElseAsync(() => Task.FromResult(Option.None<int>())));

            var eSome = Task.FromResult(Option.Some<int, string>(4));
            var eNone = Task.FromResult(Option.None<int, string>("e"));
            Assert.AreSame(eSome, eSome.FilterAsync(Even, "odd"));
            Assert.AreSame(eNone, eNone.FilterAsync(Even, "odd"));
            Assert.AreSame(eSome, eSome.OrAsync(() => 0));
            Assert.AreSame(eSome, eSome.OrAsync(() => Task.FromResult(0)));
            Assert.AreSame(eSome, eSome.ElseAsync(() => Option.None<int, string>("e")));
            Assert.AreSame(eSome, eSome.ElseAsync(() => Task.FromResult(Option.None<int, string>("e"))));
        }

        [TestMethod]
        public void DelegateTasks_AreReturnedAsIs()
        {
            var maybe = Task.FromResult(Option.Some(2));
            var either = Task.FromResult(Option.Some<int, string>(2));
            Assert.AreSame(maybe, Option.Some(4).FlatMapAsync(_ => maybe));
            Assert.AreSame(maybe, Option.None<int>().ElseAsync(() => maybe));
            Assert.AreSame(either, Option.Some<int, string>(4).FlatMapAsync(_ => either));
            Assert.AreSame(either, Option.None<int, string>("e").ElseAsync(() => either));

            var value = Task.FromResult(1);
            var done = new TaskCompletionSource().Task;
            Assert.AreSame(value, Option.Some(4).MatchAsync(_ => value, () => Task.FromResult(0)));
            Assert.AreSame(value, Option.None<int>().MatchAsync(_ => Task.FromResult(0), () => value));
            Assert.AreSame(done, Option.Some(4).MatchAsync(_ => done, () => Task.CompletedTask));
            Assert.AreSame(value, Option.None<int, string>("e").MatchAsync(_ => Task.FromResult(0), _ => value));
            Assert.AreSame(value, Task.FromResult(Option.Some(4)).MatchAsync(_ => value, () => Task.FromResult(0)));
        }

        private static readonly string[] ExpectedHandlers = ["option task", "action", "task task"];

        // The call shapes of spike S9: each must keep binding to the overload named here.
        [TestMethod]
        public async Task MatchAsync_CallShapes_BindToTheIntendedOverload()
        {
            var option = Option.Some(4);
            var task = Task.FromResult(option);
            var log = new ConcurrentQueue<string>(); // the Task.Yield continuations may run in parallel

            var asyncValue = Is<Task<int>>(option.MatchAsync(async v => v + 1, async () => 0));
            var asyncStatement = Is<Task>(option.MatchAsync(async v => { await Task.Yield(); log.Enqueue("option task"); }, async () => await Task.Yield()));
            var methodGroups = Is<Task<int>>(task.MatchAsync(Increment, Zero));
            var syncValue = Is<Task<int>>(task.MatchAsync(v => v + 1, () => 0));
            var taskAsyncValue = Is<Task<int>>(task.MatchAsync(async v => v + 1, async () => 0));
            var actions = Is<Task>(task.MatchAsync(v => log.Enqueue("action"), () => log.Enqueue("none")));
            var asyncStatements = Is<Task>(task.MatchAsync(async v => { await Task.Yield(); log.Enqueue("task task"); }, async () => await Task.Yield()));

            Assert.AreEqual(5, await asyncValue.ConfigureAwait(false));
            Assert.AreEqual(5, await methodGroups.ConfigureAwait(false));
            Assert.AreEqual(5, await syncValue.ConfigureAwait(false));
            Assert.AreEqual(5, await taskAsyncValue.ConfigureAwait(false));
            await Task.WhenAll(asyncStatement, actions, asyncStatements).ConfigureAwait(false);
            CollectionAssert.AreEquivalent(ExpectedHandlers, log.ToArray());

            static Task<int> Increment(int v) => Task.FromResult(v + 1);
            static Task<int> Zero() => Task.FromResult(0);
        }

        // Pins the static type of a call's result; `var` would accept any type.
        private static T Is<T>(T value) => value;

        [TestMethod]
        public void NoneResults_UseOneCachedTask()
        {
            var none = Option.None<int>();
            var first = none.MapAsync(x => Task.FromResult(x));
            Assert.IsTrue(first.IsCompletedSuccessfully);
            Assert.AreSame(first, none.FilterAsync(_ => Task.FromResult(true)));
            Assert.AreSame(first, Task.FromResult(Option.Some(3)).FilterAsync(Even));
            Assert.AreSame(first, Task.FromResult(none).MapAsync(Twice));
        }

        private static async Task<List<(string Name, object? Result)>> Results(TaskSource tasks)
        {
            var results = new List<(string, object?)>();
            foreach (var (name, call) in Cases(tasks))
            {
                var task = tasks.Start(call);
                await task.ConfigureAwait(false);
                results.Add((name, task.GetType().GetProperty(nameof(Task<int>.Result))!.GetValue(task)));
            }
            return results;
        }

        // Each method with a value that passes (4), a value that does not (3) and an empty optional.
        private static IEnumerable<(string Name, Func<Task> Call)> Cases(TaskSource tasks)
        {
            Func<int, Task<int>> twiceAsync = x => tasks.Of(x * 2);
            Func<int, Task<bool>> evenAsync = x => tasks.Of(x % 2 == 0);
            Func<int, Task<Option<int>>> halfAsync = x => tasks.Of(Half(x));
            Func<int, Task<Option<int, string>>> eHalfAsync = x => tasks.Of(EHalf(x));

            Option<int>[] maybes = [Option.Some(4), Option.Some(3), Option.None<int>()];
            foreach (var o in maybes)
            {
                Task<Option<int>> T() => tasks.Of(o);
                yield return ($"Maybe Option.MapAsync {o}", () => o.MapAsync(twiceAsync));
                yield return ($"Maybe Task.MapAsync(sync) {o}", () => T().MapAsync(Twice));
                yield return ($"Maybe Task.MapAsync(async) {o}", () => T().MapAsync(twiceAsync));
                yield return ($"Maybe Option.FlatMapAsync {o}", () => o.FlatMapAsync(halfAsync));
                yield return ($"Maybe Task.FlatMapAsync(sync) {o}", () => T().FlatMapAsync(Half));
                yield return ($"Maybe Task.FlatMapAsync(async) {o}", () => T().FlatMapAsync(halfAsync));
                yield return ($"Maybe Option.FlatMapAsync(to Either) {o}", () => o.FlatMapAsync(eHalfAsync));
                yield return ($"Maybe Task.FlatMapAsync(sync, to Either) {o}", () => T().FlatMapAsync(EHalf));
                yield return ($"Maybe Task.FlatMapAsync(async, to Either) {o}", () => T().FlatMapAsync(eHalfAsync));
                yield return ($"Maybe Option.FilterAsync {o}", () => o.FilterAsync(evenAsync));
                yield return ($"Maybe Task.FilterAsync(sync) {o}", () => T().FilterAsync(Even));
                yield return ($"Maybe Task.FilterAsync(async) {o}", () => T().FilterAsync(evenAsync));
                yield return ($"Maybe Task.NotNullAsync {o}", () => T().NotNullAsync());
                yield return ($"Maybe Option.OrAsync {o}", () => o.OrAsync(() => tasks.Of(9)));
                yield return ($"Maybe Task.OrAsync(sync) {o}", () => T().OrAsync(() => 9));
                yield return ($"Maybe Task.OrAsync(async) {o}", () => T().OrAsync(() => tasks.Of(9)));
                yield return ($"Maybe Option.ElseAsync {o}", () => o.ElseAsync(() => tasks.Of(Option.Some(9))));
                yield return ($"Maybe Task.ElseAsync(sync) {o}", () => T().ElseAsync(() => Option.Some(9)));
                yield return ($"Maybe Task.ElseAsync(async) {o}", () => T().ElseAsync(() => tasks.Of(Option.Some(9))));
                yield return ($"Maybe Task.WithExceptionAsync(value) {o}", () => T().WithExceptionAsync("x"));
                yield return ($"Maybe Task.WithExceptionAsync(factory) {o}", () => T().WithExceptionAsync<int, string>(() => "x"));
                yield return ($"Maybe Task.FlattenAsync {o}", () => tasks.Of(o.Map(x => Half(x))).FlattenAsync());
                yield return ($"Maybe Linq.Select {o}", () => T().Select(Twice));
                yield return ($"Maybe Linq.SelectMany {o}", () => T().SelectMany(halfAsync));
                yield return ($"Maybe Linq.SelectMany(result) {o}", () => T().SelectMany(halfAsync, (x, y) => x + y));
                yield return ($"Maybe Linq.Where {o}", () => T().Where(Even));
                yield return ($"Maybe Option.MatchAsync(value) {o}", () => o.MatchAsync(twiceAsync, () => tasks.Of(-1)));
                yield return ($"Maybe Option.MatchAsync(task) {o}", () => Recorded(log => o.MatchAsync(x => log($"some {x}", tasks), () => log("none", tasks))));
                yield return ($"Maybe Task.MatchAsync(sync value) {o}", () => T().MatchAsync(Twice, () => -1));
                yield return ($"Maybe Task.MatchAsync(async value) {o}", () => T().MatchAsync(twiceAsync, () => tasks.Of(-1)));
                yield return ($"Maybe Task.MatchAsync(action) {o}", () => Recorded(log => T().MatchAsync(x => { log($"some {x}", null); }, () => { log("none", null); })));
                yield return ($"Maybe Task.MatchAsync(task) {o}", () => Recorded(log => T().MatchAsync(x => log($"some {x}", tasks), () => log("none", tasks))));
                yield return ($"Maybe Option.TapAsync {o}", () => o.TapAsync(x => tasks.Of(x)));
                yield return ($"Maybe Option.TapNoneAsync {o}", () => o.TapNoneAsync(() => tasks.Of(0)));
                yield return ($"Maybe Task.TapAsync(action) {o}", () => T().TapAsync(x => { }));
                yield return ($"Maybe Task.TapAsync(task) {o}", () => T().TapAsync(x => tasks.Of(x)));
                yield return ($"Maybe Task.TapNoneAsync(action) {o}", () => T().TapNoneAsync(() => { }));
                yield return ($"Maybe Task.TapNoneAsync(task) {o}", () => T().TapNoneAsync(() => tasks.Of(0)));
            }

            string?[] references = ["found", null];
            foreach (var r in references)
            {
                yield return ($"Task.SomeNotNullAsync {r}", () => tasks.Of(r).SomeNotNullAsync());
                yield return ($"Task.SomeNotNullAsync(exception) {r}", () => tasks.Of(r).SomeNotNullAsync("missing"));
                yield return ($"ValueTask.SomeNotNullAsync {r}", () => new ValueTask<string?>(tasks.Of(r)).SomeNotNullAsync());
                yield return ($"ValueTask.SomeNotNullAsync(exception) {r}", () => new ValueTask<string?>(tasks.Of(r)).SomeNotNullAsync("missing"));
            }

            int?[] values = [7, null];
            foreach (var v in values)
            {
                yield return ($"Task.ToOptionAsync {v}", () => tasks.Of(v).ToOptionAsync());
                yield return ($"Task.ToOptionAsync(exception) {v}", () => tasks.Of(v).ToOptionAsync("missing"));
                yield return ($"ValueTask.ToOptionAsync {v}", () => new ValueTask<int?>(tasks.Of(v)).ToOptionAsync());
                yield return ($"ValueTask.ToOptionAsync(exception) {v}", () => new ValueTask<int?>(tasks.Of(v)).ToOptionAsync("missing"));
            }

            Option<int, string>[] eithers = [Option.Some<int, string>(4), Option.Some<int, string>(3), Option.None<int, string>("e")];
            foreach (var e in eithers)
            {
                Task<Option<int, string>> T() => tasks.Of(e);
                yield return ($"Either Option.MapAsync {e}", () => e.MapAsync(twiceAsync));
                yield return ($"Either Task.MapAsync(sync) {e}", () => T().MapAsync(Twice));
                yield return ($"Either Task.MapAsync(async) {e}", () => T().MapAsync(twiceAsync));
                yield return ($"Either Option.MapExceptionAsync {e}", () => e.MapExceptionAsync(s => tasks.Of(s + "!")));
                yield return ($"Either Task.MapExceptionAsync(sync) {e}", () => T().MapExceptionAsync(s => s + "!"));
                yield return ($"Either Task.MapExceptionAsync(async) {e}", () => T().MapExceptionAsync(s => tasks.Of(s + "!")));
                yield return ($"Either Option.FlatMapAsync {e}", () => e.FlatMapAsync(eHalfAsync));
                yield return ($"Either Task.FlatMapAsync(sync) {e}", () => T().FlatMapAsync(EHalf));
                yield return ($"Either Task.FlatMapAsync(async) {e}", () => T().FlatMapAsync(eHalfAsync));
                yield return ($"Either Option.FlatMapAsync(Maybe, value) {e}", () => e.FlatMapAsync<int, string, int>(halfAsync, "odd"));
                yield return ($"Either Option.FlatMapAsync(Maybe, factory) {e}", () => e.FlatMapAsync<int, string, int>(halfAsync, () => "odd"));
                yield return ($"Either Task.FlatMapAsync(sync Maybe, value) {e}", () => T().FlatMapAsync<int, string, int>(Half, "odd"));
                yield return ($"Either Task.FlatMapAsync(sync Maybe, factory) {e}", () => T().FlatMapAsync<int, string, int>(Half, () => "odd"));
                yield return ($"Either Task.FlatMapAsync(async Maybe, value) {e}", () => T().FlatMapAsync<int, string, int>(halfAsync, "odd"));
                yield return ($"Either Task.FlatMapAsync(async Maybe, factory) {e}", () => T().FlatMapAsync<int, string, int>(halfAsync, () => "odd"));
                yield return ($"Either Option.FilterAsync(value) {e}", () => e.FilterAsync<int, string>(evenAsync, "odd"));
                yield return ($"Either Option.FilterAsync(factory) {e}", () => e.FilterAsync<int, string>(evenAsync, () => "odd"));
                yield return ($"Either Task.FilterAsync(sync, value) {e}", () => T().FilterAsync<int, string>(Even, "odd"));
                yield return ($"Either Task.FilterAsync(sync, factory) {e}", () => T().FilterAsync<int, string>(Even, () => "odd"));
                yield return ($"Either Task.FilterAsync(async, value) {e}", () => T().FilterAsync<int, string>(evenAsync, "odd"));
                yield return ($"Either Task.FilterAsync(async, factory) {e}", () => T().FilterAsync<int, string>(evenAsync, () => "odd"));
                yield return ($"Either Task.NotNullAsync(value) {e}", () => T().NotNullAsync<int, string>("null"));
                yield return ($"Either Task.NotNullAsync(factory) {e}", () => T().NotNullAsync<int, string>(() => "null"));
                yield return ($"Either Option.OrAsync {e}", () => e.OrAsync(() => tasks.Of(9)));
                yield return ($"Either Task.OrAsync(sync) {e}", () => T().OrAsync(() => 9));
                yield return ($"Either Task.OrAsync(async) {e}", () => T().OrAsync(() => tasks.Of(9)));
                yield return ($"Either Option.ElseAsync {e}", () => e.ElseAsync(() => tasks.Of(Option.Some<int, string>(9))));
                yield return ($"Either Task.ElseAsync(sync) {e}", () => T().ElseAsync(() => Option.Some<int, string>(9)));
                yield return ($"Either Task.ElseAsync(async) {e}", () => T().ElseAsync(() => tasks.Of(Option.Some<int, string>(9))));
                yield return ($"Either Task.WithoutExceptionAsync {e}", () => T().WithoutExceptionAsync());
                yield return ($"Either Task.FlattenAsync {e}", () => tasks.Of(e.Map(x => EHalf(x))).FlattenAsync());
                yield return ($"Either Linq.Select {e}", () => T().Select(Twice));
                yield return ($"Either Linq.SelectMany {e}", () => T().SelectMany(eHalfAsync));
                yield return ($"Either Linq.SelectMany(result) {e}", () => T().SelectMany(eHalfAsync, (x, y) => x + y));
                yield return ($"Either Option.MatchAsync(value) {e}", () => e.MatchAsync(twiceAsync, s => tasks.Of(-s.Length)));
                yield return ($"Either Option.MatchAsync(task) {e}", () => Recorded(log => e.MatchAsync(x => log($"some {x}", tasks), s => log($"none {s}", tasks))));
                yield return ($"Either Task.MatchAsync(sync value) {e}", () => T().MatchAsync(Twice, s => -s.Length));
                yield return ($"Either Task.MatchAsync(async value) {e}", () => T().MatchAsync(twiceAsync, s => tasks.Of(-s.Length)));
                yield return ($"Either Task.MatchAsync(action) {e}", () => Recorded(log => T().MatchAsync(x => { log($"some {x}", null); }, s => { log($"none {s}", null); })));
                yield return ($"Either Task.MatchAsync(task) {e}", () => Recorded(log => T().MatchAsync(x => log($"some {x}", tasks), s => log($"none {s}", tasks))));
                yield return ($"Either Option.TapAsync {e}", () => e.TapAsync(x => tasks.Of(x)));
                yield return ($"Either Option.TapExceptionAsync {e}", () => e.TapExceptionAsync(s => tasks.Of(s)));
                yield return ($"Either Task.TapAsync(action) {e}", () => T().TapAsync(x => { }));
                yield return ($"Either Task.TapAsync(task) {e}", () => T().TapAsync(x => tasks.Of(x)));
                yield return ($"Either Task.TapExceptionAsync(action) {e}", () => T().TapExceptionAsync(s => { }));
                yield return ($"Either Task.TapExceptionAsync(task) {e}", () => T().TapExceptionAsync(s => tasks.Of(s)));
            }
        }

        // For MatchAsync overloads without a result: records which handler ran. The handler's task (if any) comes from
        // the TaskSource, so it is pending in the pending run.
        private delegate Task Log(string entry, TaskSource? tasks);

        private static async Task<string?> Recorded(Func<Log, Task> call)
        {
            string? entry = null;
            await call((e, tasks) =>
            {
                entry = e;
                return tasks?.Of(0) ?? Task.CompletedTask;
            }).ConfigureAwait(false);
            return entry;
        }
    }
}
