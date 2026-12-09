using System.Reflection;
using Tegl.Optional.Async.Linq;
using Tegl.Optional.Collections;

namespace Tegl.Optional.Async.Tests
{
    // The error contract of every async API, after the TAP rule
    // (https://learn.microsoft.com/dotnet/standard/asynchronous-programming-patterns/task-based-asynchronous-pattern-tap#exceptions):
    // usage errors (null arguments) throw from the call; every other error (a throwing delegate, a delegate returning a
    // null task, a faulted or canceled receiver task) is reported through the returned task, even when it completes
    // synchronously. Each table has one row per public method, so a new overload must be added here. Every table runs
    // with completed tasks (the synchronous fast paths) and with pending tasks (the async paths).
    [TestClass]
    public class AsyncErrorContractTests
    {
        private const int OptionTaskExtensionsMethodCount = 88;
        private const int OptionTaskLinqExtensionsMethodCount = 7;

        [TestMethod]
        public void PublicSurface_IsCoveredByTheTables()
        {
            const BindingFlags PublicStatic = BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly;
            Assert.AreEqual(OptionTaskExtensionsMethodCount, typeof(OptionTaskExtensions).GetMethods(PublicStatic).Length, "A method was added or removed: update the tables in this class.");
            Assert.AreEqual(OptionTaskLinqExtensionsMethodCount, typeof(OptionTaskLinqExtensions).GetMethods(PublicStatic).Length, "A method was added or removed: update the tables in this class.");
        }

        [TestMethod]
        public void NullArguments_ThrowFromTheCall()
        {
            foreach (var (name, paramName, call) in NullArgumentCases())
            {
                var exception = Assert.ThrowsExactly<ArgumentNullException>(() => { _ = call(); }, name);
                Assert.AreEqual(paramName, exception.ParamName, name);
            }
        }

        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public async Task ThrowingDelegates_FaultTheTask(bool pending)
        {
            var tasks = new TaskSource(pending);
            var fault = new InvalidOperationException("boom");
            foreach (var (name, call) in DelegateCases(tasks, fault))
            {
                var task = await Settle(tasks, call).ConfigureAwait(false);
                Assert.IsTrue(task.IsFaulted, name);
                Assert.AreSame(fault, task.Exception!.InnerException, name);
            }
        }

        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public async Task CanceledDelegates_CancelTheTask(bool pending)
        {
            var tasks = new TaskSource(pending);
            foreach (var (name, call) in DelegateCases(tasks, new OperationCanceledException()))
            {
                var task = await Settle(tasks, call).ConfigureAwait(false);
                Assert.IsTrue(task.IsCanceled, name);
            }
        }

        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public async Task NullTasksFromDelegates_FaultTheTask(bool pending)
        {
            var tasks = new TaskSource(pending);
            foreach (var (name, call) in NullTaskCases(tasks))
            {
                var task = await Settle(tasks, call).ConfigureAwait(false);
                Assert.IsTrue(task.IsFaulted, name);
                Assert.IsInstanceOfType<InvalidOperationException>(task.Exception!.InnerException, name);
                Assert.EndsWith(" must not return a null task.", task.Exception.InnerException.Message, name);
            }
        }

        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public async Task FaultedReceivers_FaultTheTask(bool pending)
        {
            var tasks = new TaskSource(pending);
            var fault = new InvalidOperationException("receiver");
            foreach (var (name, call) in ReceiverCases(tasks, fault))
            {
                var task = await Settle(tasks, call).ConfigureAwait(false);
                Assert.IsTrue(task.IsFaulted, name);
                Assert.AreSame(fault, task.Exception!.InnerException, name);
            }
        }

        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public async Task CanceledReceivers_CancelTheTask(bool pending)
        {
            var tasks = new TaskSource(pending);
            foreach (var (name, call) in ReceiverCases(tasks, fault: null))
            {
                var task = await Settle(tasks, call).ConfigureAwait(false);
                Assert.IsTrue(task.IsCanceled, name);
            }
        }

        // Calls without catching: a synchronous throw fails the test, because only usage errors may escape the call.
        // Pending inputs complete only after the call has returned.
        private static async Task<Task> Settle(TaskSource tasks, Func<Task> call)
        {
            var task = tasks.Start(call);
            await Task.WhenAny(task).ConfigureAwait(false);
            return task;
        }

        private static Task<T> NullTask<T>() => null!;

        private static IEnumerable<(string Name, string ParamName, Func<Task> Call)> NullArgumentCases()
        {
            Option<int> some = 1;
            var someTask = Task.FromResult(some);
            var eSome = Option.Some<int, string>(1);
            var eSomeTask = Task.FromResult(eSome);

            Func<int, int> map = x => x;
            Func<int, Task<int>> mapAsync = Task.FromResult;
            Func<int, Option<int>> flatMap = Option.Some;
            Func<int, Task<Option<int>>> flatMapAsync = x => Task.FromResult(Option.Some(x));
            Func<int, Option<int, string>> flatMapEither = Option.Some<int, string>;
            Func<int, Task<Option<int, string>>> flatMapEitherAsync = x => Task.FromResult(Option.Some<int, string>(x));
            Func<int, bool> predicate = _ => true;
            Func<int, Task<bool>> predicateAsync = _ => Task.FromResult(true);
            Func<int> alternative = () => 0;
            Func<Task<int>> alternativeAsync = () => Task.FromResult(0);
            Func<Option<int>> alternativeOption = () => some;
            Func<Task<Option<int>>> alternativeOptionAsync = () => someTask;
            Func<Option<int, string>> eAlternativeOption = () => eSome;
            Func<Task<Option<int, string>>> eAlternativeOptionAsync = () => eSomeTask;
            Func<string, string> mapException = e => e;
            Func<string, Task<string>> mapExceptionAsync = Task.FromResult;
            Func<string> exceptionFactory = () => "x";
            Func<int, int, int> resultSelector = (x, y) => x + y;

            // Maybe, Option<T> receiver
            yield return ("Maybe Option.MapAsync", "mapping", () => some.MapAsync((Func<int, Task<int>>)null!));
            yield return ("Maybe Option.FlatMapAsync", "mapping", () => some.FlatMapAsync((Func<int, Task<Option<int>>>)null!));
            yield return ("Maybe Option.FlatMapAsync(to Either)", "mapping", () => some.FlatMapAsync((Func<int, Task<Option<int, string>>>)null!));
            yield return ("Maybe Option.FilterAsync", "predicate", () => some.FilterAsync(null!));
            yield return ("Maybe Option.OrAsync", "alternativeFactory", () => some.OrAsync(null!));
            yield return ("Maybe Option.ElseAsync", "alternativeOptionFactory", () => some.ElseAsync(null!));

            // Maybe, Task<Option<T>> receiver
            yield return ("Maybe Task.MapAsync(sync) receiver", "optionTask", () => NullTask<Option<int>>().MapAsync(map));
            yield return ("Maybe Task.MapAsync(sync) mapping", "mapping", () => someTask.MapAsync((Func<int, int>)null!));
            yield return ("Maybe Task.MapAsync(async) receiver", "optionTask", () => NullTask<Option<int>>().MapAsync(mapAsync));
            yield return ("Maybe Task.MapAsync(async) mapping", "mapping", () => someTask.MapAsync((Func<int, Task<int>>)null!));
            yield return ("Maybe Task.FlatMapAsync(sync) receiver", "optionTask", () => NullTask<Option<int>>().FlatMapAsync(flatMap));
            yield return ("Maybe Task.FlatMapAsync(sync) mapping", "mapping", () => someTask.FlatMapAsync((Func<int, Option<int>>)null!));
            yield return ("Maybe Task.FlatMapAsync(async) receiver", "optionTask", () => NullTask<Option<int>>().FlatMapAsync(flatMapAsync));
            yield return ("Maybe Task.FlatMapAsync(async) mapping", "mapping", () => someTask.FlatMapAsync((Func<int, Task<Option<int>>>)null!));
            yield return ("Maybe Task.FlatMapAsync(sync, to Either) receiver", "optionTask", () => NullTask<Option<int>>().FlatMapAsync(flatMapEither));
            yield return ("Maybe Task.FlatMapAsync(sync, to Either) mapping", "mapping", () => someTask.FlatMapAsync((Func<int, Option<int, string>>)null!));
            yield return ("Maybe Task.FlatMapAsync(async, to Either) receiver", "optionTask", () => NullTask<Option<int>>().FlatMapAsync(flatMapEitherAsync));
            yield return ("Maybe Task.FlatMapAsync(async, to Either) mapping", "mapping", () => someTask.FlatMapAsync((Func<int, Task<Option<int, string>>>)null!));
            yield return ("Maybe Task.FilterAsync(sync) receiver", "optionTask", () => NullTask<Option<int>>().FilterAsync(predicate));
            yield return ("Maybe Task.FilterAsync(sync) predicate", "predicate", () => someTask.FilterAsync((Func<int, bool>)null!));
            yield return ("Maybe Task.FilterAsync(async) receiver", "optionTask", () => NullTask<Option<int>>().FilterAsync(predicateAsync));
            yield return ("Maybe Task.FilterAsync(async) predicate", "predicate", () => someTask.FilterAsync((Func<int, Task<bool>>)null!));
            yield return ("Maybe Task.NotNullAsync receiver", "optionTask", () => NullTask<Option<int>>().NotNullAsync());
            yield return ("Maybe Task.OrAsync(sync) receiver", "optionTask", () => NullTask<Option<int>>().OrAsync(alternative));
            yield return ("Maybe Task.OrAsync(sync) factory", "alternativeFactory", () => someTask.OrAsync((Func<int>)null!));
            yield return ("Maybe Task.OrAsync(async) receiver", "optionTask", () => NullTask<Option<int>>().OrAsync(alternativeAsync));
            yield return ("Maybe Task.OrAsync(async) factory", "alternativeFactory", () => someTask.OrAsync((Func<Task<int>>)null!));
            yield return ("Maybe Task.ElseAsync(sync) receiver", "optionTask", () => NullTask<Option<int>>().ElseAsync(alternativeOption));
            yield return ("Maybe Task.ElseAsync(sync) factory", "alternativeOptionFactory", () => someTask.ElseAsync((Func<Option<int>>)null!));
            yield return ("Maybe Task.ElseAsync(async) receiver", "optionTask", () => NullTask<Option<int>>().ElseAsync(alternativeOptionAsync));
            yield return ("Maybe Task.ElseAsync(async) factory", "alternativeOptionFactory", () => someTask.ElseAsync((Func<Task<Option<int>>>)null!));
            yield return ("Maybe Task.WithExceptionAsync(value) receiver", "optionTask", () => NullTask<Option<int>>().WithExceptionAsync("x"));
            yield return ("Maybe Task.WithExceptionAsync(factory) receiver", "optionTask", () => NullTask<Option<int>>().WithExceptionAsync<int, string>(exceptionFactory));
            yield return ("Maybe Task.WithExceptionAsync(factory) factory", "exceptionFactory", () => someTask.WithExceptionAsync<int, string>((Func<string>)null!));
            yield return ("Maybe Task.FlattenAsync receiver", "optionTask", () => NullTask<Option<Option<int>>>().FlattenAsync());

            // Either, Option<T, TException> receiver
            yield return ("Either Option.MapAsync", "mapping", () => eSome.MapAsync((Func<int, Task<int>>)null!));
            yield return ("Either Option.MapExceptionAsync", "mapping", () => eSome.MapExceptionAsync((Func<string, Task<string>>)null!));
            yield return ("Either Option.FlatMapAsync", "mapping", () => eSome.FlatMapAsync((Func<int, Task<Option<int, string>>>)null!));
            yield return ("Either Option.FlatMapAsync(Maybe, value) mapping", "mapping", () => eSome.FlatMapAsync<int, string, int>(null!, "x"));
            yield return ("Either Option.FlatMapAsync(Maybe, factory) mapping", "mapping", () => eSome.FlatMapAsync<int, string, int>(null!, exceptionFactory));
            yield return ("Either Option.FlatMapAsync(Maybe, factory) factory", "exceptionFactory", () => eSome.FlatMapAsync<int, string, int>(flatMapAsync, (Func<string>)null!));
            yield return ("Either Option.FilterAsync(value) predicate", "predicate", () => eSome.FilterAsync<int, string>(null!, "x"));
            yield return ("Either Option.FilterAsync(factory) predicate", "predicate", () => eSome.FilterAsync<int, string>(null!, exceptionFactory));
            yield return ("Either Option.FilterAsync(factory) factory", "exceptionFactory", () => eSome.FilterAsync<int, string>(predicateAsync, (Func<string>)null!));
            yield return ("Either Option.OrAsync", "alternativeFactory", () => eSome.OrAsync(null!));
            yield return ("Either Option.ElseAsync", "alternativeOptionFactory", () => eSome.ElseAsync(null!));

            // Either, Task<Option<T, TException>> receiver
            yield return ("Either Task.MapAsync(sync) receiver", "optionTask", () => NullTask<Option<int, string>>().MapAsync(map));
            yield return ("Either Task.MapAsync(sync) mapping", "mapping", () => eSomeTask.MapAsync((Func<int, int>)null!));
            yield return ("Either Task.MapAsync(async) receiver", "optionTask", () => NullTask<Option<int, string>>().MapAsync(mapAsync));
            yield return ("Either Task.MapAsync(async) mapping", "mapping", () => eSomeTask.MapAsync((Func<int, Task<int>>)null!));
            yield return ("Either Task.MapExceptionAsync(sync) receiver", "optionTask", () => NullTask<Option<int, string>>().MapExceptionAsync(mapException));
            yield return ("Either Task.MapExceptionAsync(sync) mapping", "mapping", () => eSomeTask.MapExceptionAsync((Func<string, string>)null!));
            yield return ("Either Task.MapExceptionAsync(async) receiver", "optionTask", () => NullTask<Option<int, string>>().MapExceptionAsync(mapExceptionAsync));
            yield return ("Either Task.MapExceptionAsync(async) mapping", "mapping", () => eSomeTask.MapExceptionAsync((Func<string, Task<string>>)null!));
            yield return ("Either Task.FlatMapAsync(sync) receiver", "optionTask", () => NullTask<Option<int, string>>().FlatMapAsync(flatMapEither));
            yield return ("Either Task.FlatMapAsync(sync) mapping", "mapping", () => eSomeTask.FlatMapAsync((Func<int, Option<int, string>>)null!));
            yield return ("Either Task.FlatMapAsync(async) receiver", "optionTask", () => NullTask<Option<int, string>>().FlatMapAsync(flatMapEitherAsync));
            yield return ("Either Task.FlatMapAsync(async) mapping", "mapping", () => eSomeTask.FlatMapAsync((Func<int, Task<Option<int, string>>>)null!));
            yield return ("Either Task.FlatMapAsync(sync Maybe, value) receiver", "optionTask", () => NullTask<Option<int, string>>().FlatMapAsync<int, string, int>(flatMap, "x"));
            yield return ("Either Task.FlatMapAsync(sync Maybe, value) mapping", "mapping", () => eSomeTask.FlatMapAsync<int, string, int>((Func<int, Option<int>>)null!, "x"));
            yield return ("Either Task.FlatMapAsync(sync Maybe, factory) receiver", "optionTask", () => NullTask<Option<int, string>>().FlatMapAsync<int, string, int>(flatMap, exceptionFactory));
            yield return ("Either Task.FlatMapAsync(sync Maybe, factory) mapping", "mapping", () => eSomeTask.FlatMapAsync<int, string, int>((Func<int, Option<int>>)null!, exceptionFactory));
            yield return ("Either Task.FlatMapAsync(sync Maybe, factory) factory", "exceptionFactory", () => eSomeTask.FlatMapAsync<int, string, int>(flatMap, (Func<string>)null!));
            yield return ("Either Task.FlatMapAsync(async Maybe, value) receiver", "optionTask", () => NullTask<Option<int, string>>().FlatMapAsync<int, string, int>(flatMapAsync, "x"));
            yield return ("Either Task.FlatMapAsync(async Maybe, value) mapping", "mapping", () => eSomeTask.FlatMapAsync<int, string, int>((Func<int, Task<Option<int>>>)null!, "x"));
            yield return ("Either Task.FlatMapAsync(async Maybe, factory) receiver", "optionTask", () => NullTask<Option<int, string>>().FlatMapAsync<int, string, int>(flatMapAsync, exceptionFactory));
            yield return ("Either Task.FlatMapAsync(async Maybe, factory) mapping", "mapping", () => eSomeTask.FlatMapAsync<int, string, int>((Func<int, Task<Option<int>>>)null!, exceptionFactory));
            yield return ("Either Task.FlatMapAsync(async Maybe, factory) factory", "exceptionFactory", () => eSomeTask.FlatMapAsync<int, string, int>(flatMapAsync, (Func<string>)null!));
            yield return ("Either Task.FilterAsync(sync, value) receiver", "optionTask", () => NullTask<Option<int, string>>().FilterAsync<int, string>(predicate, "x"));
            yield return ("Either Task.FilterAsync(sync, value) predicate", "predicate", () => eSomeTask.FilterAsync<int, string>((Func<int, bool>)null!, "x"));
            yield return ("Either Task.FilterAsync(sync, factory) receiver", "optionTask", () => NullTask<Option<int, string>>().FilterAsync<int, string>(predicate, exceptionFactory));
            yield return ("Either Task.FilterAsync(sync, factory) predicate", "predicate", () => eSomeTask.FilterAsync<int, string>((Func<int, bool>)null!, exceptionFactory));
            yield return ("Either Task.FilterAsync(sync, factory) factory", "exceptionFactory", () => eSomeTask.FilterAsync<int, string>(predicate, (Func<string>)null!));
            yield return ("Either Task.FilterAsync(async, value) receiver", "optionTask", () => NullTask<Option<int, string>>().FilterAsync<int, string>(predicateAsync, "x"));
            yield return ("Either Task.FilterAsync(async, value) predicate", "predicate", () => eSomeTask.FilterAsync<int, string>((Func<int, Task<bool>>)null!, "x"));
            yield return ("Either Task.FilterAsync(async, factory) receiver", "optionTask", () => NullTask<Option<int, string>>().FilterAsync<int, string>(predicateAsync, exceptionFactory));
            yield return ("Either Task.FilterAsync(async, factory) predicate", "predicate", () => eSomeTask.FilterAsync<int, string>((Func<int, Task<bool>>)null!, exceptionFactory));
            yield return ("Either Task.FilterAsync(async, factory) factory", "exceptionFactory", () => eSomeTask.FilterAsync<int, string>(predicateAsync, (Func<string>)null!));
            yield return ("Either Task.NotNullAsync(value) receiver", "optionTask", () => NullTask<Option<int, string>>().NotNullAsync<int, string>("x"));
            yield return ("Either Task.NotNullAsync(factory) receiver", "optionTask", () => NullTask<Option<int, string>>().NotNullAsync<int, string>(exceptionFactory));
            yield return ("Either Task.NotNullAsync(factory) factory", "exceptionFactory", () => eSomeTask.NotNullAsync<int, string>((Func<string>)null!));
            yield return ("Either Task.OrAsync(sync) receiver", "optionTask", () => NullTask<Option<int, string>>().OrAsync(alternative));
            yield return ("Either Task.OrAsync(sync) factory", "alternativeFactory", () => eSomeTask.OrAsync((Func<int>)null!));
            yield return ("Either Task.OrAsync(async) receiver", "optionTask", () => NullTask<Option<int, string>>().OrAsync(alternativeAsync));
            yield return ("Either Task.OrAsync(async) factory", "alternativeFactory", () => eSomeTask.OrAsync((Func<Task<int>>)null!));
            yield return ("Either Task.ElseAsync(sync) receiver", "optionTask", () => NullTask<Option<int, string>>().ElseAsync(eAlternativeOption));
            yield return ("Either Task.ElseAsync(sync) factory", "alternativeOptionFactory", () => eSomeTask.ElseAsync((Func<Option<int, string>>)null!));
            yield return ("Either Task.ElseAsync(async) receiver", "optionTask", () => NullTask<Option<int, string>>().ElseAsync(eAlternativeOptionAsync));
            yield return ("Either Task.ElseAsync(async) factory", "alternativeOptionFactory", () => eSomeTask.ElseAsync((Func<Task<Option<int, string>>>)null!));
            yield return ("Either Task.WithoutExceptionAsync receiver", "optionTask", () => NullTask<Option<int, string>>().WithoutExceptionAsync());
            yield return ("Either Task.FlattenAsync receiver", "optionTask", () => NullTask<Option<Option<int, string>, string>>().FlattenAsync());

            // MatchAsync
            Func<int, int> matchSome = x => x;
            Func<int> matchNone = () => 0;
            Func<int, Task<int>> matchSomeAsync = Task.FromResult;
            Func<Task<int>> matchNoneAsync = () => Task.FromResult(0);
            Action<int> doSome = _ => { };
            Action doNone = () => { };
            Func<int, Task> doSomeAsync = _ => Task.CompletedTask;
            Func<Task> doNoneAsync = () => Task.CompletedTask;
            Func<string, int> eMatchNone = e => e.Length;
            Func<string, Task<int>> eMatchNoneAsync = e => Task.FromResult(e.Length);
            Action<string> eDoNone = _ => { };
            Func<string, Task> eDoNoneAsync = _ => Task.CompletedTask;

            yield return ("Maybe Option.MatchAsync(value) some", "some", () => some.MatchAsync((Func<int, Task<int>>)null!, matchNoneAsync));
            yield return ("Maybe Option.MatchAsync(value) none", "none", () => some.MatchAsync(matchSomeAsync, (Func<Task<int>>)null!));
            yield return ("Maybe Option.MatchAsync(task) some", "some", () => some.MatchAsync((Func<int, Task>)null!, doNoneAsync));
            yield return ("Maybe Option.MatchAsync(task) none", "none", () => some.MatchAsync(doSomeAsync, (Func<Task>)null!));
            yield return ("Maybe Task.MatchAsync(sync value) receiver", "optionTask", () => NullTask<Option<int>>().MatchAsync(matchSome, matchNone));
            yield return ("Maybe Task.MatchAsync(sync value) some", "some", () => someTask.MatchAsync((Func<int, int>)null!, matchNone));
            yield return ("Maybe Task.MatchAsync(sync value) none", "none", () => someTask.MatchAsync(matchSome, (Func<int>)null!));
            yield return ("Maybe Task.MatchAsync(async value) receiver", "optionTask", () => NullTask<Option<int>>().MatchAsync(matchSomeAsync, matchNoneAsync));
            yield return ("Maybe Task.MatchAsync(async value) some", "some", () => someTask.MatchAsync((Func<int, Task<int>>)null!, matchNoneAsync));
            yield return ("Maybe Task.MatchAsync(async value) none", "none", () => someTask.MatchAsync(matchSomeAsync, (Func<Task<int>>)null!));
            yield return ("Maybe Task.MatchAsync(action) receiver", "optionTask", () => NullTask<Option<int>>().MatchAsync(doSome, doNone));
            yield return ("Maybe Task.MatchAsync(action) some", "some", () => someTask.MatchAsync((Action<int>)null!, doNone));
            yield return ("Maybe Task.MatchAsync(action) none", "none", () => someTask.MatchAsync(doSome, (Action)null!));
            yield return ("Maybe Task.MatchAsync(task) receiver", "optionTask", () => NullTask<Option<int>>().MatchAsync(doSomeAsync, doNoneAsync));
            yield return ("Maybe Task.MatchAsync(task) some", "some", () => someTask.MatchAsync((Func<int, Task>)null!, doNoneAsync));
            yield return ("Maybe Task.MatchAsync(task) none", "none", () => someTask.MatchAsync(doSomeAsync, (Func<Task>)null!));
            yield return ("Either Option.MatchAsync(value) some", "some", () => eSome.MatchAsync((Func<int, Task<int>>)null!, eMatchNoneAsync));
            yield return ("Either Option.MatchAsync(value) none", "none", () => eSome.MatchAsync(matchSomeAsync, (Func<string, Task<int>>)null!));
            yield return ("Either Option.MatchAsync(task) some", "some", () => eSome.MatchAsync((Func<int, Task>)null!, eDoNoneAsync));
            yield return ("Either Option.MatchAsync(task) none", "none", () => eSome.MatchAsync(doSomeAsync, (Func<string, Task>)null!));
            yield return ("Either Task.MatchAsync(sync value) receiver", "optionTask", () => NullTask<Option<int, string>>().MatchAsync(matchSome, eMatchNone));
            yield return ("Either Task.MatchAsync(sync value) some", "some", () => eSomeTask.MatchAsync((Func<int, int>)null!, eMatchNone));
            yield return ("Either Task.MatchAsync(sync value) none", "none", () => eSomeTask.MatchAsync(matchSome, (Func<string, int>)null!));
            yield return ("Either Task.MatchAsync(async value) receiver", "optionTask", () => NullTask<Option<int, string>>().MatchAsync(matchSomeAsync, eMatchNoneAsync));
            yield return ("Either Task.MatchAsync(async value) some", "some", () => eSomeTask.MatchAsync((Func<int, Task<int>>)null!, eMatchNoneAsync));
            yield return ("Either Task.MatchAsync(async value) none", "none", () => eSomeTask.MatchAsync(matchSomeAsync, (Func<string, Task<int>>)null!));
            yield return ("Either Task.MatchAsync(action) receiver", "optionTask", () => NullTask<Option<int, string>>().MatchAsync(doSome, eDoNone));
            yield return ("Either Task.MatchAsync(action) some", "some", () => eSomeTask.MatchAsync((Action<int>)null!, eDoNone));
            yield return ("Either Task.MatchAsync(action) none", "none", () => eSomeTask.MatchAsync(doSome, (Action<string>)null!));
            yield return ("Either Task.MatchAsync(task) receiver", "optionTask", () => NullTask<Option<int, string>>().MatchAsync(doSomeAsync, eDoNoneAsync));
            yield return ("Either Task.MatchAsync(task) some", "some", () => eSomeTask.MatchAsync((Func<int, Task>)null!, eDoNoneAsync));
            yield return ("Either Task.MatchAsync(task) none", "none", () => eSomeTask.MatchAsync(doSomeAsync, (Func<string, Task>)null!));

            // TapAsync / TapNoneAsync / TapExceptionAsync
            yield return ("Maybe Option.TapAsync", "some", () => some.TapAsync((Func<int, Task>)null!));
            yield return ("Maybe Option.TapNoneAsync", "none", () => some.TapNoneAsync(null!));
            yield return ("Maybe Task.TapAsync(action) receiver", "optionTask", () => NullTask<Option<int>>().TapAsync(doSome));
            yield return ("Maybe Task.TapAsync(action) some", "some", () => someTask.TapAsync((Action<int>)null!));
            yield return ("Maybe Task.TapAsync(task) receiver", "optionTask", () => NullTask<Option<int>>().TapAsync(doSomeAsync));
            yield return ("Maybe Task.TapAsync(task) some", "some", () => someTask.TapAsync((Func<int, Task>)null!));
            yield return ("Maybe Task.TapNoneAsync(action) receiver", "optionTask", () => NullTask<Option<int>>().TapNoneAsync(doNone));
            yield return ("Maybe Task.TapNoneAsync(action) none", "none", () => someTask.TapNoneAsync((Action)null!));
            yield return ("Maybe Task.TapNoneAsync(task) receiver", "optionTask", () => NullTask<Option<int>>().TapNoneAsync(doNoneAsync));
            yield return ("Maybe Task.TapNoneAsync(task) none", "none", () => someTask.TapNoneAsync((Func<Task>)null!));
            yield return ("Either Option.TapAsync", "some", () => eSome.TapAsync((Func<int, Task>)null!));
            yield return ("Either Option.TapExceptionAsync", "none", () => eSome.TapExceptionAsync(null!));
            yield return ("Either Task.TapAsync(action) receiver", "optionTask", () => NullTask<Option<int, string>>().TapAsync(doSome));
            yield return ("Either Task.TapAsync(action) some", "some", () => eSomeTask.TapAsync((Action<int>)null!));
            yield return ("Either Task.TapAsync(task) receiver", "optionTask", () => NullTask<Option<int, string>>().TapAsync(doSomeAsync));
            yield return ("Either Task.TapAsync(task) some", "some", () => eSomeTask.TapAsync((Func<int, Task>)null!));
            yield return ("Either Task.TapExceptionAsync(action) receiver", "optionTask", () => NullTask<Option<int, string>>().TapExceptionAsync(eDoNone));
            yield return ("Either Task.TapExceptionAsync(action) none", "none", () => eSomeTask.TapExceptionAsync((Action<string>)null!));
            yield return ("Either Task.TapExceptionAsync(task) receiver", "optionTask", () => NullTask<Option<int, string>>().TapExceptionAsync(eDoNoneAsync));
            yield return ("Either Task.TapExceptionAsync(task) none", "none", () => eSomeTask.TapExceptionAsync((Func<string, Task>)null!));

            // SomeNotNullAsync / ToOptionAsync (ValueTask receivers cannot be null)
            yield return ("Task.SomeNotNullAsync", "task", () => NullTask<string?>().SomeNotNullAsync());
            yield return ("Task.SomeNotNullAsync(exception)", "task", () => NullTask<string?>().SomeNotNullAsync("missing"));
            yield return ("Task.ToOptionAsync", "task", () => NullTask<int?>().ToOptionAsync());
            yield return ("Task.ToOptionAsync(exception)", "task", () => NullTask<int?>().ToOptionAsync("missing"));

            // TraverseAsync (Tegl.Optional.Collections)
            int[] source = [1, 2];
            yield return ("Maybe TraverseAsync source", "source", () => ((int[])null!).TraverseAsync(flatMapAsync));
            yield return ("Maybe TraverseAsync selector", "selector", () => source.TraverseAsync((Func<int, Task<Option<int>>>)null!));
            yield return ("Either TraverseAsync source", "source", () => ((int[])null!).TraverseAsync(flatMapEitherAsync));
            yield return ("Either TraverseAsync selector", "selector", () => source.TraverseAsync((Func<int, Task<Option<int, string>>>)null!));

            // Query syntax on Task<Option<T>> and Task<Option<T, TException>>
            yield return ("Maybe Linq.Select source", "source", () => NullTask<Option<int>>().Select(map));
            yield return ("Maybe Linq.Select selector", "selector", () => someTask.Select((Func<int, int>)null!));
            yield return ("Maybe Linq.SelectMany source", "source", () => NullTask<Option<int>>().SelectMany(flatMapAsync));
            yield return ("Maybe Linq.SelectMany selector", "selector", () => someTask.SelectMany((Func<int, Task<Option<int>>>)null!));
            yield return ("Maybe Linq.SelectMany(result) source", "source", () => NullTask<Option<int>>().SelectMany(flatMapAsync, resultSelector));
            yield return ("Maybe Linq.SelectMany(result) collectionSelector", "collectionSelector", () => someTask.SelectMany((Func<int, Task<Option<int>>>)null!, resultSelector));
            yield return ("Maybe Linq.SelectMany(result) resultSelector", "resultSelector", () => someTask.SelectMany(flatMapAsync, (Func<int, int, int>)null!));
            yield return ("Maybe Linq.Where source", "source", () => NullTask<Option<int>>().Where(predicate));
            yield return ("Maybe Linq.Where predicate", "predicate", () => someTask.Where(null!));
            yield return ("Either Linq.Select source", "source", () => NullTask<Option<int, string>>().Select(map));
            yield return ("Either Linq.Select selector", "selector", () => eSomeTask.Select((Func<int, int>)null!));
            yield return ("Either Linq.SelectMany source", "source", () => NullTask<Option<int, string>>().SelectMany(flatMapEitherAsync));
            yield return ("Either Linq.SelectMany selector", "selector", () => eSomeTask.SelectMany((Func<int, Task<Option<int, string>>>)null!));
            yield return ("Either Linq.SelectMany(result) source", "source", () => NullTask<Option<int, string>>().SelectMany(flatMapEitherAsync, resultSelector));
            yield return ("Either Linq.SelectMany(result) collectionSelector", "collectionSelector", () => eSomeTask.SelectMany((Func<int, Task<Option<int, string>>>)null!, resultSelector));
            yield return ("Either Linq.SelectMany(result) resultSelector", "resultSelector", () => eSomeTask.SelectMany(flatMapEitherAsync, (Func<int, int, int>)null!));

            // CombineAsync
            Func<int, int, int, int> add3 = (x, y, z) => x + y + z;
            Func<int, int, int, int, int> add4 = (w, x, y, z) => w + x + y + z;
            yield return ("CombineAsync(2) first task", "tasks", () => (NullTask<Option<int, string>>(), eSomeTask).CombineAsync(resultSelector));
            yield return ("CombineAsync(2) second task", "tasks", () => (eSomeTask, NullTask<Option<int, string>>()).CombineAsync(resultSelector));
            yield return ("CombineAsync(2) selector", "selector", () => (eSomeTask, eSomeTask).CombineAsync((Func<int, int, int>)null!));
            yield return ("CombineAsync(3) third task", "tasks", () => (eSomeTask, eSomeTask, NullTask<Option<int, string>>()).CombineAsync(add3));
            yield return ("CombineAsync(3) selector", "selector", () => (eSomeTask, eSomeTask, eSomeTask).CombineAsync((Func<int, int, int, int>)null!));
            yield return ("CombineAsync(4) fourth task", "tasks", () => (eSomeTask, eSomeTask, eSomeTask, NullTask<Option<int, string>>()).CombineAsync(add4));
            yield return ("CombineAsync(4) selector", "selector", () => (eSomeTask, eSomeTask, eSomeTask, eSomeTask).CombineAsync((Func<int, int, int, int, int>)null!));
        }

        // Every delegate a method invokes throws `fault`; the receiver is chosen so that the delegate runs.
        // Receivers and valid delegate tasks come from `tasks`, fresh for each row.
        private static IEnumerable<(string Name, Func<Task> Call)> DelegateCases(TaskSource tasks, Exception fault)
        {
            Option<int> some = 1;
            var none = Option.None<int>();
            var eSome = Option.Some<int, string>(1);
            var eNone = Option.None<int, string>("e");
            Task<Option<int>> SomeTask() => tasks.Of(some);
            Task<Option<int>> NoneTask() => tasks.Of(none);
            Task<Option<int, string>> ESomeTask() => tasks.Of(eSome);
            Task<Option<int, string>> ENoneTask() => tasks.Of(eNone);

            Func<int, int> map = _ => throw fault;
            Func<int, Task<int>> mapAsync = _ => throw fault;
            Func<int, Option<int>> flatMap = _ => throw fault;
            Func<int, Task<Option<int>>> flatMapAsync = _ => throw fault;
            Func<int, Option<int, string>> flatMapEither = _ => throw fault;
            Func<int, Task<Option<int, string>>> flatMapEitherAsync = _ => throw fault;
            Func<int, bool> predicate = _ => throw fault;
            Func<int, Task<bool>> predicateAsync = _ => throw fault;
            Func<int> alternative = () => throw fault;
            Func<Task<int>> alternativeAsync = () => throw fault;
            Func<Option<int>> alternativeOption = () => throw fault;
            Func<Task<Option<int>>> alternativeOptionAsync = () => throw fault;
            Func<Option<int, string>> eAlternativeOption = () => throw fault;
            Func<Task<Option<int, string>>> eAlternativeOptionAsync = () => throw fault;
            Func<string, string> mapException = _ => throw fault;
            Func<string, Task<string>> mapExceptionAsync = _ => throw fault;
            Func<string> exceptionFactory = () => throw fault;
            Func<int, int, int> resultSelector = (_, _) => throw fault;

            // Valid delegates that lead to a throwing factory or result selector.
            Func<int, Option<int>> toNone = _ => Option.None<int>();
            Func<int, Task<Option<int>>> toNoneAsync = _ => tasks.Of(Option.None<int>());
            Func<int, bool> rejects = _ => false;
            Func<int, Task<bool>> rejectsAsync = _ => tasks.Of(false);
            Func<int, Task<Option<int>>> keep = x => tasks.Of(Option.Some(x));
            Func<int, Task<Option<int, string>>> eKeep = x => tasks.Of(Option.Some<int, string>(x));

            yield return ("Maybe Option.MapAsync", () => some.MapAsync(mapAsync));
            yield return ("Maybe Task.MapAsync(sync)", () => SomeTask().MapAsync(map));
            yield return ("Maybe Task.MapAsync(async)", () => SomeTask().MapAsync(mapAsync));
            yield return ("Maybe Option.FlatMapAsync", () => some.FlatMapAsync(flatMapAsync));
            yield return ("Maybe Task.FlatMapAsync(sync)", () => SomeTask().FlatMapAsync(flatMap));
            yield return ("Maybe Task.FlatMapAsync(async)", () => SomeTask().FlatMapAsync(flatMapAsync));
            yield return ("Maybe Option.FlatMapAsync(to Either)", () => some.FlatMapAsync(flatMapEitherAsync));
            yield return ("Maybe Task.FlatMapAsync(sync, to Either)", () => SomeTask().FlatMapAsync(flatMapEither));
            yield return ("Maybe Task.FlatMapAsync(async, to Either)", () => SomeTask().FlatMapAsync(flatMapEitherAsync));
            yield return ("Maybe Option.FilterAsync", () => some.FilterAsync(predicateAsync));
            yield return ("Maybe Task.FilterAsync(sync)", () => SomeTask().FilterAsync(predicate));
            yield return ("Maybe Task.FilterAsync(async)", () => SomeTask().FilterAsync(predicateAsync));
            yield return ("Maybe Option.OrAsync", () => none.OrAsync(alternativeAsync));
            yield return ("Maybe Task.OrAsync(sync)", () => NoneTask().OrAsync(alternative));
            yield return ("Maybe Task.OrAsync(async)", () => NoneTask().OrAsync(alternativeAsync));
            yield return ("Maybe Option.ElseAsync", () => none.ElseAsync(alternativeOptionAsync));
            yield return ("Maybe Task.ElseAsync(sync)", () => NoneTask().ElseAsync(alternativeOption));
            yield return ("Maybe Task.ElseAsync(async)", () => NoneTask().ElseAsync(alternativeOptionAsync));
            yield return ("Maybe Task.WithExceptionAsync(factory)", () => NoneTask().WithExceptionAsync<int, string>(exceptionFactory));

            yield return ("Either Option.MapAsync", () => eSome.MapAsync(mapAsync));
            yield return ("Either Task.MapAsync(sync)", () => ESomeTask().MapAsync(map));
            yield return ("Either Task.MapAsync(async)", () => ESomeTask().MapAsync(mapAsync));
            yield return ("Either Option.MapExceptionAsync", () => eNone.MapExceptionAsync(mapExceptionAsync));
            yield return ("Either Task.MapExceptionAsync(sync)", () => ENoneTask().MapExceptionAsync(mapException));
            yield return ("Either Task.MapExceptionAsync(async)", () => ENoneTask().MapExceptionAsync(mapExceptionAsync));
            yield return ("Either Option.FlatMapAsync", () => eSome.FlatMapAsync(flatMapEitherAsync));
            yield return ("Either Task.FlatMapAsync(sync)", () => ESomeTask().FlatMapAsync(flatMapEither));
            yield return ("Either Task.FlatMapAsync(async)", () => ESomeTask().FlatMapAsync(flatMapEitherAsync));
            yield return ("Either Option.FlatMapAsync(Maybe, value)", () => eSome.FlatMapAsync<int, string, int>(flatMapAsync, "x"));
            yield return ("Either Option.FlatMapAsync(Maybe, factory)", () => eSome.FlatMapAsync<int, string, int>(flatMapAsync, () => "x"));
            yield return ("Either Option.FlatMapAsync(Maybe, factory) factory", () => eSome.FlatMapAsync<int, string, int>(toNoneAsync, exceptionFactory));
            yield return ("Either Task.FlatMapAsync(sync Maybe, value)", () => ESomeTask().FlatMapAsync<int, string, int>(flatMap, "x"));
            yield return ("Either Task.FlatMapAsync(sync Maybe, factory)", () => ESomeTask().FlatMapAsync<int, string, int>(flatMap, () => "x"));
            yield return ("Either Task.FlatMapAsync(sync Maybe, factory) factory", () => ESomeTask().FlatMapAsync<int, string, int>(toNone, exceptionFactory));
            yield return ("Either Task.FlatMapAsync(async Maybe, value)", () => ESomeTask().FlatMapAsync<int, string, int>(flatMapAsync, "x"));
            yield return ("Either Task.FlatMapAsync(async Maybe, factory)", () => ESomeTask().FlatMapAsync<int, string, int>(flatMapAsync, () => "x"));
            yield return ("Either Task.FlatMapAsync(async Maybe, factory) factory", () => ESomeTask().FlatMapAsync<int, string, int>(toNoneAsync, exceptionFactory));
            yield return ("Either Option.FilterAsync(value)", () => eSome.FilterAsync<int, string>(predicateAsync, "x"));
            yield return ("Either Option.FilterAsync(factory)", () => eSome.FilterAsync<int, string>(predicateAsync, () => "x"));
            yield return ("Either Option.FilterAsync(factory) factory", () => eSome.FilterAsync<int, string>(rejectsAsync, exceptionFactory));
            yield return ("Either Task.FilterAsync(sync, value)", () => ESomeTask().FilterAsync<int, string>(predicate, "x"));
            yield return ("Either Task.FilterAsync(sync, factory)", () => ESomeTask().FilterAsync<int, string>(predicate, () => "x"));
            yield return ("Either Task.FilterAsync(sync, factory) factory", () => ESomeTask().FilterAsync<int, string>(rejects, exceptionFactory));
            yield return ("Either Task.FilterAsync(async, value)", () => ESomeTask().FilterAsync<int, string>(predicateAsync, "x"));
            yield return ("Either Task.FilterAsync(async, factory)", () => ESomeTask().FilterAsync<int, string>(predicateAsync, () => "x"));
            yield return ("Either Task.FilterAsync(async, factory) factory", () => ESomeTask().FilterAsync<int, string>(rejectsAsync, exceptionFactory));
            yield return ("Either Task.NotNullAsync(factory) factory", () => tasks.Of(Option.Some<string?, string>(null)).NotNullAsync<string?, string>(exceptionFactory));
            yield return ("Either Option.OrAsync", () => eNone.OrAsync(alternativeAsync));
            yield return ("Either Task.OrAsync(sync)", () => ENoneTask().OrAsync(alternative));
            yield return ("Either Task.OrAsync(async)", () => ENoneTask().OrAsync(alternativeAsync));
            yield return ("Either Option.ElseAsync", () => eNone.ElseAsync(eAlternativeOptionAsync));
            yield return ("Either Task.ElseAsync(sync)", () => ENoneTask().ElseAsync(eAlternativeOption));
            yield return ("Either Task.ElseAsync(async)", () => ENoneTask().ElseAsync(eAlternativeOptionAsync));

            // MatchAsync: both handlers throw; each method runs once with a value and once without.
            Func<int, int> matchSome = _ => throw fault;
            Func<int> matchNone = () => throw fault;
            Func<int, Task<int>> matchSomeAsync = _ => throw fault;
            Func<Task<int>> matchNoneAsync = () => throw fault;
            Action<int> doSome = _ => throw fault;
            Action doNone = () => throw fault;
            Func<int, Task> doSomeAsync = _ => throw fault;
            Func<Task> doNoneAsync = () => throw fault;
            Func<string, int> eMatchNone = _ => throw fault;
            Func<string, Task<int>> eMatchNoneAsync = _ => throw fault;
            Action<string> eDoNone = _ => throw fault;
            Func<string, Task> eDoNoneAsync = _ => throw fault;
            foreach (var hasValue in new[] { true, false })
            {
                var o = hasValue ? some : none;
                var e = hasValue ? eSome : eNone;
                Task<Option<int>> T() => tasks.Of(o);
                Task<Option<int, string>> ET() => tasks.Of(e);
                yield return ($"Maybe Option.MatchAsync(value) {o}", () => o.MatchAsync(matchSomeAsync, matchNoneAsync));
                yield return ($"Maybe Option.MatchAsync(task) {o}", () => o.MatchAsync(doSomeAsync, doNoneAsync));
                yield return ($"Maybe Task.MatchAsync(sync value) {o}", () => T().MatchAsync(matchSome, matchNone));
                yield return ($"Maybe Task.MatchAsync(async value) {o}", () => T().MatchAsync(matchSomeAsync, matchNoneAsync));
                yield return ($"Maybe Task.MatchAsync(action) {o}", () => T().MatchAsync(doSome, doNone));
                yield return ($"Maybe Task.MatchAsync(task) {o}", () => T().MatchAsync(doSomeAsync, doNoneAsync));
                yield return ($"Either Option.MatchAsync(value) {e}", () => e.MatchAsync(matchSomeAsync, eMatchNoneAsync));
                yield return ($"Either Option.MatchAsync(task) {e}", () => e.MatchAsync(doSomeAsync, eDoNoneAsync));
                yield return ($"Either Task.MatchAsync(sync value) {e}", () => ET().MatchAsync(matchSome, eMatchNone));
                yield return ($"Either Task.MatchAsync(async value) {e}", () => ET().MatchAsync(matchSomeAsync, eMatchNoneAsync));
                yield return ($"Either Task.MatchAsync(action) {e}", () => ET().MatchAsync(doSome, eDoNone));
                yield return ($"Either Task.MatchAsync(task) {e}", () => ET().MatchAsync(doSomeAsync, eDoNoneAsync));
            }

            yield return ("Maybe Option.TapAsync", () => some.TapAsync(doSomeAsync));
            yield return ("Maybe Option.TapNoneAsync", () => none.TapNoneAsync(doNoneAsync));
            yield return ("Maybe Task.TapAsync(action)", () => SomeTask().TapAsync(doSome));
            yield return ("Maybe Task.TapAsync(task)", () => SomeTask().TapAsync(doSomeAsync));
            yield return ("Maybe Task.TapNoneAsync(action)", () => NoneTask().TapNoneAsync(doNone));
            yield return ("Maybe Task.TapNoneAsync(task)", () => NoneTask().TapNoneAsync(doNoneAsync));
            yield return ("Either Option.TapAsync", () => eSome.TapAsync(doSomeAsync));
            yield return ("Either Option.TapExceptionAsync", () => eNone.TapExceptionAsync(eDoNoneAsync));
            yield return ("Either Task.TapAsync(action)", () => ESomeTask().TapAsync(doSome));
            yield return ("Either Task.TapAsync(task)", () => ESomeTask().TapAsync(doSomeAsync));
            yield return ("Either Task.TapExceptionAsync(action)", () => ENoneTask().TapExceptionAsync(eDoNone));
            yield return ("Either Task.TapExceptionAsync(task)", () => ENoneTask().TapExceptionAsync(eDoNoneAsync));

            int[] source = [1, 2];
            yield return ("Maybe TraverseAsync", () => source.TraverseAsync(flatMapAsync));
            yield return ("Either TraverseAsync", () => source.TraverseAsync(flatMapEitherAsync));

            yield return ("Maybe Linq.Select", () => SomeTask().Select(map));
            yield return ("Maybe Linq.SelectMany", () => SomeTask().SelectMany(flatMapAsync));
            yield return ("Maybe Linq.SelectMany(result) collectionSelector", () => SomeTask().SelectMany(flatMapAsync, (x, y) => x + y));
            yield return ("Maybe Linq.SelectMany(result) resultSelector", () => SomeTask().SelectMany(keep, resultSelector));
            yield return ("Maybe Linq.Where", () => SomeTask().Where(predicate));
            yield return ("Either Linq.Select", () => ESomeTask().Select(map));
            yield return ("Either Linq.SelectMany", () => ESomeTask().SelectMany(flatMapEitherAsync));
            yield return ("Either Linq.SelectMany(result) collectionSelector", () => ESomeTask().SelectMany(flatMapEitherAsync, (x, y) => x + y));
            yield return ("Either Linq.SelectMany(result) resultSelector", () => ESomeTask().SelectMany(eKeep, resultSelector));

            yield return ("CombineAsync(2) selector", () => (ESomeTask(), ESomeTask()).CombineAsync(resultSelector));
            yield return ("CombineAsync(3) selector", () => (ESomeTask(), ESomeTask(), ESomeTask()).CombineAsync<int, int, int, int, string>((_, _, _) => throw fault));
            yield return ("CombineAsync(4) selector", () => (ESomeTask(), ESomeTask(), ESomeTask(), ESomeTask()).CombineAsync<int, int, int, int, int, string>((_, _, _, _) => throw fault));
        }

        // Every Task-returning delegate returns null.
        private static IEnumerable<(string Name, Func<Task> Call)> NullTaskCases(TaskSource tasks)
        {
            Option<int> some = 1;
            var none = Option.None<int>();
            var eSome = Option.Some<int, string>(1);
            var eNone = Option.None<int, string>("e");
            Task<Option<int>> SomeTask() => tasks.Of(some);
            Task<Option<int>> NoneTask() => tasks.Of(none);
            Task<Option<int, string>> ESomeTask() => tasks.Of(eSome);
            Task<Option<int, string>> ENoneTask() => tasks.Of(eNone);

            Func<int, Task<int>> mapAsync = _ => null!;
            Func<int, Task<Option<int>>> flatMapAsync = _ => null!;
            Func<int, Task<Option<int, string>>> flatMapEitherAsync = _ => null!;
            Func<int, Task<bool>> predicateAsync = _ => null!;
            Func<Task<int>> alternativeAsync = () => null!;
            Func<Task<Option<int>>> alternativeOptionAsync = () => null!;
            Func<Task<Option<int, string>>> eAlternativeOptionAsync = () => null!;
            Func<string, Task<string>> mapExceptionAsync = _ => null!;

            yield return ("Maybe Option.MapAsync", () => some.MapAsync(mapAsync));
            yield return ("Maybe Task.MapAsync(async)", () => SomeTask().MapAsync(mapAsync));
            yield return ("Maybe Option.FlatMapAsync", () => some.FlatMapAsync(flatMapAsync));
            yield return ("Maybe Task.FlatMapAsync(async)", () => SomeTask().FlatMapAsync(flatMapAsync));
            yield return ("Maybe Option.FlatMapAsync(to Either)", () => some.FlatMapAsync(flatMapEitherAsync));
            yield return ("Maybe Task.FlatMapAsync(async, to Either)", () => SomeTask().FlatMapAsync(flatMapEitherAsync));
            yield return ("Maybe Option.FilterAsync", () => some.FilterAsync(predicateAsync));
            yield return ("Maybe Task.FilterAsync(async)", () => SomeTask().FilterAsync(predicateAsync));
            yield return ("Maybe Option.OrAsync", () => none.OrAsync(alternativeAsync));
            yield return ("Maybe Task.OrAsync(async)", () => NoneTask().OrAsync(alternativeAsync));
            yield return ("Maybe Option.ElseAsync", () => none.ElseAsync(alternativeOptionAsync));
            yield return ("Maybe Task.ElseAsync(async)", () => NoneTask().ElseAsync(alternativeOptionAsync));

            yield return ("Either Option.MapAsync", () => eSome.MapAsync(mapAsync));
            yield return ("Either Task.MapAsync(async)", () => ESomeTask().MapAsync(mapAsync));
            yield return ("Either Option.MapExceptionAsync", () => eNone.MapExceptionAsync(mapExceptionAsync));
            yield return ("Either Task.MapExceptionAsync(async)", () => ENoneTask().MapExceptionAsync(mapExceptionAsync));
            yield return ("Either Option.FlatMapAsync", () => eSome.FlatMapAsync(flatMapEitherAsync));
            yield return ("Either Task.FlatMapAsync(async)", () => ESomeTask().FlatMapAsync(flatMapEitherAsync));
            yield return ("Either Option.FlatMapAsync(Maybe, value)", () => eSome.FlatMapAsync<int, string, int>(flatMapAsync, "x"));
            yield return ("Either Option.FlatMapAsync(Maybe, factory)", () => eSome.FlatMapAsync<int, string, int>(flatMapAsync, () => "x"));
            yield return ("Either Task.FlatMapAsync(async Maybe, value)", () => ESomeTask().FlatMapAsync<int, string, int>(flatMapAsync, "x"));
            yield return ("Either Task.FlatMapAsync(async Maybe, factory)", () => ESomeTask().FlatMapAsync<int, string, int>(flatMapAsync, () => "x"));
            yield return ("Either Option.FilterAsync(value)", () => eSome.FilterAsync<int, string>(predicateAsync, "x"));
            yield return ("Either Option.FilterAsync(factory)", () => eSome.FilterAsync<int, string>(predicateAsync, () => "x"));
            yield return ("Either Task.FilterAsync(async, value)", () => ESomeTask().FilterAsync<int, string>(predicateAsync, "x"));
            yield return ("Either Task.FilterAsync(async, factory)", () => ESomeTask().FilterAsync<int, string>(predicateAsync, () => "x"));
            yield return ("Either Option.OrAsync", () => eNone.OrAsync(alternativeAsync));
            yield return ("Either Task.OrAsync(async)", () => ENoneTask().OrAsync(alternativeAsync));
            yield return ("Either Option.ElseAsync", () => eNone.ElseAsync(eAlternativeOptionAsync));
            yield return ("Either Task.ElseAsync(async)", () => ENoneTask().ElseAsync(eAlternativeOptionAsync));

            // MatchAsync: each async handler returns null, with and without a value.
            Func<int, Task<int>> matchSomeAsync = _ => null!;
            Func<Task<int>> matchNoneAsync = () => null!;
            Func<int, Task> doSomeAsync = _ => null!;
            Func<Task> doNoneAsync = () => null!;
            Func<string, Task<int>> eMatchNoneAsync = _ => null!;
            Func<string, Task> eDoNoneAsync = _ => null!;
            foreach (var hasValue in new[] { true, false })
            {
                var o = hasValue ? some : none;
                var e = hasValue ? eSome : eNone;
                Task<Option<int>> T() => tasks.Of(o);
                Task<Option<int, string>> ET() => tasks.Of(e);
                yield return ($"Maybe Option.MatchAsync(value) {o}", () => o.MatchAsync(matchSomeAsync, matchNoneAsync));
                yield return ($"Maybe Option.MatchAsync(task) {o}", () => o.MatchAsync(doSomeAsync, doNoneAsync));
                yield return ($"Maybe Task.MatchAsync(async value) {o}", () => T().MatchAsync(matchSomeAsync, matchNoneAsync));
                yield return ($"Maybe Task.MatchAsync(task) {o}", () => T().MatchAsync(doSomeAsync, doNoneAsync));
                yield return ($"Either Option.MatchAsync(value) {e}", () => e.MatchAsync(matchSomeAsync, eMatchNoneAsync));
                yield return ($"Either Option.MatchAsync(task) {e}", () => e.MatchAsync(doSomeAsync, eDoNoneAsync));
                yield return ($"Either Task.MatchAsync(async value) {e}", () => ET().MatchAsync(matchSomeAsync, eMatchNoneAsync));
                yield return ($"Either Task.MatchAsync(task) {e}", () => ET().MatchAsync(doSomeAsync, eDoNoneAsync));
            }

            yield return ("Maybe Option.TapAsync", () => some.TapAsync(doSomeAsync));
            yield return ("Maybe Option.TapNoneAsync", () => none.TapNoneAsync(doNoneAsync));
            yield return ("Maybe Task.TapAsync(task)", () => SomeTask().TapAsync(doSomeAsync));
            yield return ("Maybe Task.TapNoneAsync(task)", () => NoneTask().TapNoneAsync(doNoneAsync));
            yield return ("Either Option.TapAsync", () => eSome.TapAsync(doSomeAsync));
            yield return ("Either Option.TapExceptionAsync", () => eNone.TapExceptionAsync(eDoNoneAsync));
            yield return ("Either Task.TapAsync(task)", () => ESomeTask().TapAsync(doSomeAsync));
            yield return ("Either Task.TapExceptionAsync(task)", () => ENoneTask().TapExceptionAsync(eDoNoneAsync));
            int[] source = [1, 2];
            yield return ("Maybe TraverseAsync", () => source.TraverseAsync(flatMapAsync));
            yield return ("Either TraverseAsync", () => source.TraverseAsync(flatMapEitherAsync));

            yield return ("Maybe Linq.SelectMany", () => SomeTask().SelectMany(flatMapAsync));
            yield return ("Maybe Linq.SelectMany(result)", () => SomeTask().SelectMany(flatMapAsync, (x, y) => x + y));
            yield return ("Either Linq.SelectMany", () => ESomeTask().SelectMany(flatMapEitherAsync));
            yield return ("Either Linq.SelectMany(result)", () => ESomeTask().SelectMany(flatMapEitherAsync, (x, y) => x + y));
        }

        // Every Task-receiver method, with a receiver that is faulted with `fault`, or canceled when `fault` is null.
        private static IEnumerable<(string Name, Func<Task> Call)> ReceiverCases(TaskSource tasks, Exception? fault)
        {
            Task<Option<int>> Maybe() => tasks.Failed<Option<int>>(fault);
            Task<Option<int, string>> Either() => tasks.Failed<Option<int, string>>(fault);

            Func<int, int> map = x => x;
            Func<int, Task<int>> mapAsync = Task.FromResult;
            Func<int, Option<int>> flatMap = Option.Some;
            Func<int, Task<Option<int>>> flatMapAsync = x => Task.FromResult(Option.Some(x));
            Func<int, Option<int, string>> flatMapEither = Option.Some<int, string>;
            Func<int, Task<Option<int, string>>> flatMapEitherAsync = x => Task.FromResult(Option.Some<int, string>(x));
            Func<int, bool> predicate = _ => true;
            Func<int, Task<bool>> predicateAsync = _ => Task.FromResult(true);
            Func<string, string> mapException = e => e;
            Func<string, Task<string>> mapExceptionAsync = Task.FromResult;
            Func<string> exceptionFactory = () => "x";

            yield return ("Maybe Task.MapAsync(sync)", () => Maybe().MapAsync(map));
            yield return ("Maybe Task.MapAsync(async)", () => Maybe().MapAsync(mapAsync));
            yield return ("Maybe Task.FlatMapAsync(sync)", () => Maybe().FlatMapAsync(flatMap));
            yield return ("Maybe Task.FlatMapAsync(async)", () => Maybe().FlatMapAsync(flatMapAsync));
            yield return ("Maybe Task.FlatMapAsync(sync, to Either)", () => Maybe().FlatMapAsync(flatMapEither));
            yield return ("Maybe Task.FlatMapAsync(async, to Either)", () => Maybe().FlatMapAsync(flatMapEitherAsync));
            yield return ("Maybe Task.FilterAsync(sync)", () => Maybe().FilterAsync(predicate));
            yield return ("Maybe Task.FilterAsync(async)", () => Maybe().FilterAsync(predicateAsync));
            yield return ("Maybe Task.NotNullAsync", () => Maybe().NotNullAsync());
            yield return ("Maybe Task.OrAsync(sync)", () => Maybe().OrAsync(() => 0));
            yield return ("Maybe Task.OrAsync(async)", () => Maybe().OrAsync(() => Task.FromResult(0)));
            yield return ("Maybe Task.ElseAsync(sync)", () => Maybe().ElseAsync(() => Option.None<int>()));
            yield return ("Maybe Task.ElseAsync(async)", () => Maybe().ElseAsync(() => Task.FromResult(Option.None<int>())));
            yield return ("Maybe Task.WithExceptionAsync(value)", () => Maybe().WithExceptionAsync("x"));
            yield return ("Maybe Task.WithExceptionAsync(factory)", () => Maybe().WithExceptionAsync<int, string>(exceptionFactory));
            yield return ("Maybe Task.FlattenAsync", () => tasks.Failed<Option<Option<int>>>(fault).FlattenAsync());

            yield return ("Either Task.MapAsync(sync)", () => Either().MapAsync(map));
            yield return ("Either Task.MapAsync(async)", () => Either().MapAsync(mapAsync));
            yield return ("Either Task.MapExceptionAsync(sync)", () => Either().MapExceptionAsync(mapException));
            yield return ("Either Task.MapExceptionAsync(async)", () => Either().MapExceptionAsync(mapExceptionAsync));
            yield return ("Either Task.FlatMapAsync(sync)", () => Either().FlatMapAsync(flatMapEither));
            yield return ("Either Task.FlatMapAsync(async)", () => Either().FlatMapAsync(flatMapEitherAsync));
            yield return ("Either Task.FlatMapAsync(sync Maybe, value)", () => Either().FlatMapAsync<int, string, int>(flatMap, "x"));
            yield return ("Either Task.FlatMapAsync(sync Maybe, factory)", () => Either().FlatMapAsync<int, string, int>(flatMap, exceptionFactory));
            yield return ("Either Task.FlatMapAsync(async Maybe, value)", () => Either().FlatMapAsync<int, string, int>(flatMapAsync, "x"));
            yield return ("Either Task.FlatMapAsync(async Maybe, factory)", () => Either().FlatMapAsync<int, string, int>(flatMapAsync, exceptionFactory));
            yield return ("Either Task.FilterAsync(sync, value)", () => Either().FilterAsync<int, string>(predicate, "x"));
            yield return ("Either Task.FilterAsync(sync, factory)", () => Either().FilterAsync<int, string>(predicate, exceptionFactory));
            yield return ("Either Task.FilterAsync(async, value)", () => Either().FilterAsync<int, string>(predicateAsync, "x"));
            yield return ("Either Task.FilterAsync(async, factory)", () => Either().FilterAsync<int, string>(predicateAsync, exceptionFactory));
            yield return ("Either Task.NotNullAsync(value)", () => Either().NotNullAsync<int, string>("x"));
            yield return ("Either Task.NotNullAsync(factory)", () => Either().NotNullAsync<int, string>(exceptionFactory));
            yield return ("Either Task.OrAsync(sync)", () => Either().OrAsync(() => 0));
            yield return ("Either Task.OrAsync(async)", () => Either().OrAsync(() => Task.FromResult(0)));
            yield return ("Either Task.ElseAsync(sync)", () => Either().ElseAsync(() => Option.None<int, string>("e")));
            yield return ("Either Task.ElseAsync(async)", () => Either().ElseAsync(() => Task.FromResult(Option.None<int, string>("e"))));
            yield return ("Either Task.WithoutExceptionAsync", () => Either().WithoutExceptionAsync());
            yield return ("Either Task.FlattenAsync", () => tasks.Failed<Option<Option<int, string>, string>>(fault).FlattenAsync());

            yield return ("Maybe Task.MatchAsync(sync value)", () => Maybe().MatchAsync(x => x, () => 0));
            yield return ("Maybe Task.MatchAsync(async value)", () => Maybe().MatchAsync(x => Task.FromResult(x), () => Task.FromResult(0)));
            yield return ("Maybe Task.MatchAsync(action)", () => Maybe().MatchAsync(_ => { }, () => { }));
            yield return ("Maybe Task.MatchAsync(task)", () => Maybe().MatchAsync(_ => Task.CompletedTask, () => Task.CompletedTask));
            yield return ("Either Task.MatchAsync(sync value)", () => Either().MatchAsync(x => x, e => e.Length));
            yield return ("Either Task.MatchAsync(async value)", () => Either().MatchAsync(x => Task.FromResult(x), e => Task.FromResult(e.Length)));
            yield return ("Either Task.MatchAsync(action)", () => Either().MatchAsync(_ => { }, _ => { }));
            yield return ("Either Task.MatchAsync(task)", () => Either().MatchAsync(_ => Task.CompletedTask, _ => Task.CompletedTask));

            yield return ("Maybe Task.TapAsync(action)", () => Maybe().TapAsync(_ => { }));
            yield return ("Maybe Task.TapAsync(task)", () => Maybe().TapAsync(_ => Task.CompletedTask));
            yield return ("Maybe Task.TapNoneAsync(action)", () => Maybe().TapNoneAsync(() => { }));
            yield return ("Maybe Task.TapNoneAsync(task)", () => Maybe().TapNoneAsync(() => Task.CompletedTask));
            yield return ("Either Task.TapAsync(action)", () => Either().TapAsync(_ => { }));
            yield return ("Either Task.TapAsync(task)", () => Either().TapAsync(_ => Task.CompletedTask));
            yield return ("Either Task.TapExceptionAsync(action)", () => Either().TapExceptionAsync(_ => { }));
            yield return ("Either Task.TapExceptionAsync(task)", () => Either().TapExceptionAsync(_ => Task.CompletedTask));

            yield return ("Task.SomeNotNullAsync", () => tasks.Failed<string?>(fault).SomeNotNullAsync());
            yield return ("Task.SomeNotNullAsync(exception)", () => tasks.Failed<string?>(fault).SomeNotNullAsync("missing"));
            yield return ("ValueTask.SomeNotNullAsync", () => new ValueTask<string?>(tasks.Failed<string?>(fault)).SomeNotNullAsync());
            yield return ("ValueTask.SomeNotNullAsync(exception)", () => new ValueTask<string?>(tasks.Failed<string?>(fault)).SomeNotNullAsync("missing"));
            yield return ("Task.ToOptionAsync", () => tasks.Failed<int?>(fault).ToOptionAsync());
            yield return ("Task.ToOptionAsync(exception)", () => tasks.Failed<int?>(fault).ToOptionAsync("missing"));
            yield return ("ValueTask.ToOptionAsync", () => new ValueTask<int?>(tasks.Failed<int?>(fault)).ToOptionAsync());
            yield return ("ValueTask.ToOptionAsync(exception)", () => new ValueTask<int?>(tasks.Failed<int?>(fault)).ToOptionAsync("missing"));

            yield return ("Maybe Linq.Select", () => Maybe().Select(map));
            yield return ("Maybe Linq.SelectMany", () => Maybe().SelectMany(flatMapAsync));
            yield return ("Maybe Linq.SelectMany(result)", () => Maybe().SelectMany(flatMapAsync, (x, y) => x + y));
            yield return ("Maybe Linq.Where", () => Maybe().Where(predicate));
            yield return ("Either Linq.Select", () => Either().Select(map));
            yield return ("Either Linq.SelectMany", () => Either().SelectMany(flatMapEitherAsync));
            yield return ("Either Linq.SelectMany(result)", () => Either().SelectMany(flatMapEitherAsync, (x, y) => x + y));

            // Every position fails; with values elsewhere, the failure still wins over the selector.
            var value = Task.FromResult(Option.Some<int, string>(1));
            yield return ("CombineAsync(2) first", () => (Either(), value).CombineAsync((x, y) => x + y));
            yield return ("CombineAsync(2) second", () => (value, Either()).CombineAsync((x, y) => x + y));
            yield return ("CombineAsync(3) third", () => (value, value, Either()).CombineAsync((x, y, z) => x + y + z));
            yield return ("CombineAsync(4) fourth", () => (value, value, value, Either()).CombineAsync((w, x, y, z) => w + x + y + z));
        }
    }
}
