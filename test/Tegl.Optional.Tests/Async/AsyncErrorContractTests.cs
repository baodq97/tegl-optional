using System.Reflection;
using System.Threading;
using Tegl.Optional.Async.Linq;

namespace Tegl.Optional.Async.Tests
{
    // The error contract of every async API, after the TAP rule
    // (https://learn.microsoft.com/dotnet/standard/asynchronous-programming-patterns/task-based-asynchronous-pattern-tap#exceptions):
    // usage errors (null arguments) throw from the call; every other error (a throwing delegate, a delegate returning a
    // null task, a faulted or canceled receiver task) is reported through the returned task, even when it completes
    // synchronously. Each table has one row per public method, so a new overload must be added here.
    [TestClass]
    public class AsyncErrorContractTests
    {
        private const int OptionTaskExtensionsMethodCount = 53;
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
        public async Task ThrowingDelegates_FaultTheTask()
        {
            var fault = new InvalidOperationException("boom");
            foreach (var (name, call) in DelegateCases(fault))
            {
                var task = await Settle(call).ConfigureAwait(false);
                Assert.IsTrue(task.IsFaulted, name);
                Assert.AreSame(fault, task.Exception!.InnerException, name);
            }
        }

        [TestMethod]
        public async Task CanceledDelegates_CancelTheTask()
        {
            foreach (var (name, call) in DelegateCases(new OperationCanceledException()))
            {
                var task = await Settle(call).ConfigureAwait(false);
                Assert.IsTrue(task.IsCanceled, name);
            }
        }

        [TestMethod]
        public async Task NullTasksFromDelegates_FaultTheTask()
        {
            foreach (var (name, call) in NullTaskCases())
            {
                var task = await Settle(call).ConfigureAwait(false);
                Assert.IsTrue(task.IsFaulted, name);
                Assert.IsInstanceOfType<InvalidOperationException>(task.Exception!.InnerException, name);
                Assert.EndsWith(" must not return a null task.", task.Exception.InnerException.Message, name);
            }
        }

        [TestMethod]
        public async Task FaultedReceivers_FaultTheTask()
        {
            var fault = new InvalidOperationException("receiver");
            foreach (var (name, call) in ReceiverCases(fault))
            {
                var task = await Settle(call).ConfigureAwait(false);
                Assert.IsTrue(task.IsFaulted, name);
                Assert.AreSame(fault, task.Exception!.InnerException, name);
            }
        }

        [TestMethod]
        public async Task CanceledReceivers_CancelTheTask()
        {
            foreach (var (name, call) in ReceiverCases(fault: null))
            {
                var task = await Settle(call).ConfigureAwait(false);
                Assert.IsTrue(task.IsCanceled, name);
            }
        }

        // Calls without catching: a synchronous throw fails the test, because only usage errors may escape the call.
        private static async Task<Task> Settle(Func<Task> call)
        {
            var task = call();
            await Task.WhenAny(task).ConfigureAwait(false);
            return task;
        }

        private static Task<T> NullTask<T>() => null!;

        private static Task<T> Receiver<T>(Exception? fault) =>
            fault is null ? Task.FromCanceled<T>(new CancellationToken(canceled: true)) : Task.FromException<T>(fault);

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
        }

        // Every delegate a method invokes throws `fault`; the receiver is chosen so that the delegate runs.
        private static IEnumerable<(string Name, Func<Task> Call)> DelegateCases(Exception fault)
        {
            Option<int> some = 1;
            var none = Option.None<int>();
            var someTask = Task.FromResult(some);
            var noneTask = Task.FromResult(none);
            var eSome = Option.Some<int, string>(1);
            var eNone = Option.None<int, string>("e");
            var eSomeTask = Task.FromResult(eSome);
            var eNoneTask = Task.FromResult(eNone);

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
            Func<int, Task<Option<int>>> toNoneAsync = _ => Task.FromResult(Option.None<int>());
            Func<int, bool> rejects = _ => false;
            Func<int, Task<bool>> rejectsAsync = _ => Task.FromResult(false);
            Func<int, Task<Option<int>>> keep = x => Task.FromResult(Option.Some(x));
            Func<int, Task<Option<int, string>>> eKeep = x => Task.FromResult(Option.Some<int, string>(x));

            yield return ("Maybe Option.MapAsync", () => some.MapAsync(mapAsync));
            yield return ("Maybe Task.MapAsync(sync)", () => someTask.MapAsync(map));
            yield return ("Maybe Task.MapAsync(async)", () => someTask.MapAsync(mapAsync));
            yield return ("Maybe Option.FlatMapAsync", () => some.FlatMapAsync(flatMapAsync));
            yield return ("Maybe Task.FlatMapAsync(sync)", () => someTask.FlatMapAsync(flatMap));
            yield return ("Maybe Task.FlatMapAsync(async)", () => someTask.FlatMapAsync(flatMapAsync));
            yield return ("Maybe Option.FlatMapAsync(to Either)", () => some.FlatMapAsync(flatMapEitherAsync));
            yield return ("Maybe Task.FlatMapAsync(sync, to Either)", () => someTask.FlatMapAsync(flatMapEither));
            yield return ("Maybe Task.FlatMapAsync(async, to Either)", () => someTask.FlatMapAsync(flatMapEitherAsync));
            yield return ("Maybe Option.FilterAsync", () => some.FilterAsync(predicateAsync));
            yield return ("Maybe Task.FilterAsync(sync)", () => someTask.FilterAsync(predicate));
            yield return ("Maybe Task.FilterAsync(async)", () => someTask.FilterAsync(predicateAsync));
            yield return ("Maybe Option.OrAsync", () => none.OrAsync(alternativeAsync));
            yield return ("Maybe Task.OrAsync(sync)", () => noneTask.OrAsync(alternative));
            yield return ("Maybe Task.OrAsync(async)", () => noneTask.OrAsync(alternativeAsync));
            yield return ("Maybe Option.ElseAsync", () => none.ElseAsync(alternativeOptionAsync));
            yield return ("Maybe Task.ElseAsync(sync)", () => noneTask.ElseAsync(alternativeOption));
            yield return ("Maybe Task.ElseAsync(async)", () => noneTask.ElseAsync(alternativeOptionAsync));
            yield return ("Maybe Task.WithExceptionAsync(factory)", () => noneTask.WithExceptionAsync<int, string>(exceptionFactory));

            yield return ("Either Option.MapAsync", () => eSome.MapAsync(mapAsync));
            yield return ("Either Task.MapAsync(sync)", () => eSomeTask.MapAsync(map));
            yield return ("Either Task.MapAsync(async)", () => eSomeTask.MapAsync(mapAsync));
            yield return ("Either Option.MapExceptionAsync", () => eNone.MapExceptionAsync(mapExceptionAsync));
            yield return ("Either Task.MapExceptionAsync(sync)", () => eNoneTask.MapExceptionAsync(mapException));
            yield return ("Either Task.MapExceptionAsync(async)", () => eNoneTask.MapExceptionAsync(mapExceptionAsync));
            yield return ("Either Option.FlatMapAsync", () => eSome.FlatMapAsync(flatMapEitherAsync));
            yield return ("Either Task.FlatMapAsync(sync)", () => eSomeTask.FlatMapAsync(flatMapEither));
            yield return ("Either Task.FlatMapAsync(async)", () => eSomeTask.FlatMapAsync(flatMapEitherAsync));
            yield return ("Either Option.FlatMapAsync(Maybe, value)", () => eSome.FlatMapAsync<int, string, int>(flatMapAsync, "x"));
            yield return ("Either Option.FlatMapAsync(Maybe, factory)", () => eSome.FlatMapAsync<int, string, int>(flatMapAsync, () => "x"));
            yield return ("Either Option.FlatMapAsync(Maybe, factory) factory", () => eSome.FlatMapAsync<int, string, int>(toNoneAsync, exceptionFactory));
            yield return ("Either Task.FlatMapAsync(sync Maybe, value)", () => eSomeTask.FlatMapAsync<int, string, int>(flatMap, "x"));
            yield return ("Either Task.FlatMapAsync(sync Maybe, factory)", () => eSomeTask.FlatMapAsync<int, string, int>(flatMap, () => "x"));
            yield return ("Either Task.FlatMapAsync(sync Maybe, factory) factory", () => eSomeTask.FlatMapAsync<int, string, int>(toNone, exceptionFactory));
            yield return ("Either Task.FlatMapAsync(async Maybe, value)", () => eSomeTask.FlatMapAsync<int, string, int>(flatMapAsync, "x"));
            yield return ("Either Task.FlatMapAsync(async Maybe, factory)", () => eSomeTask.FlatMapAsync<int, string, int>(flatMapAsync, () => "x"));
            yield return ("Either Task.FlatMapAsync(async Maybe, factory) factory", () => eSomeTask.FlatMapAsync<int, string, int>(toNoneAsync, exceptionFactory));
            yield return ("Either Option.FilterAsync(value)", () => eSome.FilterAsync<int, string>(predicateAsync, "x"));
            yield return ("Either Option.FilterAsync(factory)", () => eSome.FilterAsync<int, string>(predicateAsync, () => "x"));
            yield return ("Either Option.FilterAsync(factory) factory", () => eSome.FilterAsync<int, string>(rejectsAsync, exceptionFactory));
            yield return ("Either Task.FilterAsync(sync, value)", () => eSomeTask.FilterAsync<int, string>(predicate, "x"));
            yield return ("Either Task.FilterAsync(sync, factory)", () => eSomeTask.FilterAsync<int, string>(predicate, () => "x"));
            yield return ("Either Task.FilterAsync(sync, factory) factory", () => eSomeTask.FilterAsync<int, string>(rejects, exceptionFactory));
            yield return ("Either Task.FilterAsync(async, value)", () => eSomeTask.FilterAsync<int, string>(predicateAsync, "x"));
            yield return ("Either Task.FilterAsync(async, factory)", () => eSomeTask.FilterAsync<int, string>(predicateAsync, () => "x"));
            yield return ("Either Task.FilterAsync(async, factory) factory", () => eSomeTask.FilterAsync<int, string>(rejectsAsync, exceptionFactory));
            yield return ("Either Task.NotNullAsync(factory) factory", () => Task.FromResult(Option.Some<string?, string>(null)).NotNullAsync<string?, string>(exceptionFactory));
            yield return ("Either Option.OrAsync", () => eNone.OrAsync(alternativeAsync));
            yield return ("Either Task.OrAsync(sync)", () => eNoneTask.OrAsync(alternative));
            yield return ("Either Task.OrAsync(async)", () => eNoneTask.OrAsync(alternativeAsync));
            yield return ("Either Option.ElseAsync", () => eNone.ElseAsync(eAlternativeOptionAsync));
            yield return ("Either Task.ElseAsync(sync)", () => eNoneTask.ElseAsync(eAlternativeOption));
            yield return ("Either Task.ElseAsync(async)", () => eNoneTask.ElseAsync(eAlternativeOptionAsync));

            yield return ("Maybe Linq.Select", () => someTask.Select(map));
            yield return ("Maybe Linq.SelectMany", () => someTask.SelectMany(flatMapAsync));
            yield return ("Maybe Linq.SelectMany(result) collectionSelector", () => someTask.SelectMany(flatMapAsync, (x, y) => x + y));
            yield return ("Maybe Linq.SelectMany(result) resultSelector", () => someTask.SelectMany(keep, resultSelector));
            yield return ("Maybe Linq.Where", () => someTask.Where(predicate));
            yield return ("Either Linq.Select", () => eSomeTask.Select(map));
            yield return ("Either Linq.SelectMany", () => eSomeTask.SelectMany(flatMapEitherAsync));
            yield return ("Either Linq.SelectMany(result) collectionSelector", () => eSomeTask.SelectMany(flatMapEitherAsync, (x, y) => x + y));
            yield return ("Either Linq.SelectMany(result) resultSelector", () => eSomeTask.SelectMany(eKeep, resultSelector));
        }

        // Every Task-returning delegate returns null.
        private static IEnumerable<(string Name, Func<Task> Call)> NullTaskCases()
        {
            Option<int> some = 1;
            var none = Option.None<int>();
            var someTask = Task.FromResult(some);
            var noneTask = Task.FromResult(none);
            var eSome = Option.Some<int, string>(1);
            var eNone = Option.None<int, string>("e");
            var eSomeTask = Task.FromResult(eSome);
            var eNoneTask = Task.FromResult(eNone);

            Func<int, Task<int>> mapAsync = _ => null!;
            Func<int, Task<Option<int>>> flatMapAsync = _ => null!;
            Func<int, Task<Option<int, string>>> flatMapEitherAsync = _ => null!;
            Func<int, Task<bool>> predicateAsync = _ => null!;
            Func<Task<int>> alternativeAsync = () => null!;
            Func<Task<Option<int>>> alternativeOptionAsync = () => null!;
            Func<Task<Option<int, string>>> eAlternativeOptionAsync = () => null!;
            Func<string, Task<string>> mapExceptionAsync = _ => null!;

            yield return ("Maybe Option.MapAsync", () => some.MapAsync(mapAsync));
            yield return ("Maybe Task.MapAsync(async)", () => someTask.MapAsync(mapAsync));
            yield return ("Maybe Option.FlatMapAsync", () => some.FlatMapAsync(flatMapAsync));
            yield return ("Maybe Task.FlatMapAsync(async)", () => someTask.FlatMapAsync(flatMapAsync));
            yield return ("Maybe Option.FlatMapAsync(to Either)", () => some.FlatMapAsync(flatMapEitherAsync));
            yield return ("Maybe Task.FlatMapAsync(async, to Either)", () => someTask.FlatMapAsync(flatMapEitherAsync));
            yield return ("Maybe Option.FilterAsync", () => some.FilterAsync(predicateAsync));
            yield return ("Maybe Task.FilterAsync(async)", () => someTask.FilterAsync(predicateAsync));
            yield return ("Maybe Option.OrAsync", () => none.OrAsync(alternativeAsync));
            yield return ("Maybe Task.OrAsync(async)", () => noneTask.OrAsync(alternativeAsync));
            yield return ("Maybe Option.ElseAsync", () => none.ElseAsync(alternativeOptionAsync));
            yield return ("Maybe Task.ElseAsync(async)", () => noneTask.ElseAsync(alternativeOptionAsync));

            yield return ("Either Option.MapAsync", () => eSome.MapAsync(mapAsync));
            yield return ("Either Task.MapAsync(async)", () => eSomeTask.MapAsync(mapAsync));
            yield return ("Either Option.MapExceptionAsync", () => eNone.MapExceptionAsync(mapExceptionAsync));
            yield return ("Either Task.MapExceptionAsync(async)", () => eNoneTask.MapExceptionAsync(mapExceptionAsync));
            yield return ("Either Option.FlatMapAsync", () => eSome.FlatMapAsync(flatMapEitherAsync));
            yield return ("Either Task.FlatMapAsync(async)", () => eSomeTask.FlatMapAsync(flatMapEitherAsync));
            yield return ("Either Option.FlatMapAsync(Maybe, value)", () => eSome.FlatMapAsync<int, string, int>(flatMapAsync, "x"));
            yield return ("Either Option.FlatMapAsync(Maybe, factory)", () => eSome.FlatMapAsync<int, string, int>(flatMapAsync, () => "x"));
            yield return ("Either Task.FlatMapAsync(async Maybe, value)", () => eSomeTask.FlatMapAsync<int, string, int>(flatMapAsync, "x"));
            yield return ("Either Task.FlatMapAsync(async Maybe, factory)", () => eSomeTask.FlatMapAsync<int, string, int>(flatMapAsync, () => "x"));
            yield return ("Either Option.FilterAsync(value)", () => eSome.FilterAsync<int, string>(predicateAsync, "x"));
            yield return ("Either Option.FilterAsync(factory)", () => eSome.FilterAsync<int, string>(predicateAsync, () => "x"));
            yield return ("Either Task.FilterAsync(async, value)", () => eSomeTask.FilterAsync<int, string>(predicateAsync, "x"));
            yield return ("Either Task.FilterAsync(async, factory)", () => eSomeTask.FilterAsync<int, string>(predicateAsync, () => "x"));
            yield return ("Either Option.OrAsync", () => eNone.OrAsync(alternativeAsync));
            yield return ("Either Task.OrAsync(async)", () => eNoneTask.OrAsync(alternativeAsync));
            yield return ("Either Option.ElseAsync", () => eNone.ElseAsync(eAlternativeOptionAsync));
            yield return ("Either Task.ElseAsync(async)", () => eNoneTask.ElseAsync(eAlternativeOptionAsync));

            yield return ("Maybe Linq.SelectMany", () => someTask.SelectMany(flatMapAsync));
            yield return ("Maybe Linq.SelectMany(result)", () => someTask.SelectMany(flatMapAsync, (x, y) => x + y));
            yield return ("Either Linq.SelectMany", () => eSomeTask.SelectMany(flatMapEitherAsync));
            yield return ("Either Linq.SelectMany(result)", () => eSomeTask.SelectMany(flatMapEitherAsync, (x, y) => x + y));
        }

        // Every Task-receiver method, with a receiver that is faulted with `fault`, or canceled when `fault` is null.
        private static IEnumerable<(string Name, Func<Task> Call)> ReceiverCases(Exception? fault)
        {
            var maybe = Receiver<Option<int>>(fault);
            var either = Receiver<Option<int, string>>(fault);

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

            yield return ("Maybe Task.MapAsync(sync)", () => maybe.MapAsync(map));
            yield return ("Maybe Task.MapAsync(async)", () => maybe.MapAsync(mapAsync));
            yield return ("Maybe Task.FlatMapAsync(sync)", () => maybe.FlatMapAsync(flatMap));
            yield return ("Maybe Task.FlatMapAsync(async)", () => maybe.FlatMapAsync(flatMapAsync));
            yield return ("Maybe Task.FlatMapAsync(sync, to Either)", () => maybe.FlatMapAsync(flatMapEither));
            yield return ("Maybe Task.FlatMapAsync(async, to Either)", () => maybe.FlatMapAsync(flatMapEitherAsync));
            yield return ("Maybe Task.FilterAsync(sync)", () => maybe.FilterAsync(predicate));
            yield return ("Maybe Task.FilterAsync(async)", () => maybe.FilterAsync(predicateAsync));
            yield return ("Maybe Task.NotNullAsync", () => maybe.NotNullAsync());
            yield return ("Maybe Task.OrAsync(sync)", () => maybe.OrAsync(() => 0));
            yield return ("Maybe Task.OrAsync(async)", () => maybe.OrAsync(() => Task.FromResult(0)));
            yield return ("Maybe Task.ElseAsync(sync)", () => maybe.ElseAsync(() => Option.None<int>()));
            yield return ("Maybe Task.ElseAsync(async)", () => maybe.ElseAsync(() => Task.FromResult(Option.None<int>())));
            yield return ("Maybe Task.WithExceptionAsync(value)", () => maybe.WithExceptionAsync("x"));
            yield return ("Maybe Task.WithExceptionAsync(factory)", () => maybe.WithExceptionAsync<int, string>(exceptionFactory));
            yield return ("Maybe Task.FlattenAsync", () => Receiver<Option<Option<int>>>(fault).FlattenAsync());

            yield return ("Either Task.MapAsync(sync)", () => either.MapAsync(map));
            yield return ("Either Task.MapAsync(async)", () => either.MapAsync(mapAsync));
            yield return ("Either Task.MapExceptionAsync(sync)", () => either.MapExceptionAsync(mapException));
            yield return ("Either Task.MapExceptionAsync(async)", () => either.MapExceptionAsync(mapExceptionAsync));
            yield return ("Either Task.FlatMapAsync(sync)", () => either.FlatMapAsync(flatMapEither));
            yield return ("Either Task.FlatMapAsync(async)", () => either.FlatMapAsync(flatMapEitherAsync));
            yield return ("Either Task.FlatMapAsync(sync Maybe, value)", () => either.FlatMapAsync<int, string, int>(flatMap, "x"));
            yield return ("Either Task.FlatMapAsync(sync Maybe, factory)", () => either.FlatMapAsync<int, string, int>(flatMap, exceptionFactory));
            yield return ("Either Task.FlatMapAsync(async Maybe, value)", () => either.FlatMapAsync<int, string, int>(flatMapAsync, "x"));
            yield return ("Either Task.FlatMapAsync(async Maybe, factory)", () => either.FlatMapAsync<int, string, int>(flatMapAsync, exceptionFactory));
            yield return ("Either Task.FilterAsync(sync, value)", () => either.FilterAsync<int, string>(predicate, "x"));
            yield return ("Either Task.FilterAsync(sync, factory)", () => either.FilterAsync<int, string>(predicate, exceptionFactory));
            yield return ("Either Task.FilterAsync(async, value)", () => either.FilterAsync<int, string>(predicateAsync, "x"));
            yield return ("Either Task.FilterAsync(async, factory)", () => either.FilterAsync<int, string>(predicateAsync, exceptionFactory));
            yield return ("Either Task.NotNullAsync(value)", () => either.NotNullAsync<int, string>("x"));
            yield return ("Either Task.NotNullAsync(factory)", () => either.NotNullAsync<int, string>(exceptionFactory));
            yield return ("Either Task.OrAsync(sync)", () => either.OrAsync(() => 0));
            yield return ("Either Task.OrAsync(async)", () => either.OrAsync(() => Task.FromResult(0)));
            yield return ("Either Task.ElseAsync(sync)", () => either.ElseAsync(() => Option.None<int, string>("e")));
            yield return ("Either Task.ElseAsync(async)", () => either.ElseAsync(() => Task.FromResult(Option.None<int, string>("e"))));
            yield return ("Either Task.WithoutExceptionAsync", () => either.WithoutExceptionAsync());
            yield return ("Either Task.FlattenAsync", () => Receiver<Option<Option<int, string>, string>>(fault).FlattenAsync());

            yield return ("Maybe Linq.Select", () => maybe.Select(map));
            yield return ("Maybe Linq.SelectMany", () => maybe.SelectMany(flatMapAsync));
            yield return ("Maybe Linq.SelectMany(result)", () => maybe.SelectMany(flatMapAsync, (x, y) => x + y));
            yield return ("Maybe Linq.Where", () => maybe.Where(predicate));
            yield return ("Either Linq.Select", () => either.Select(map));
            yield return ("Either Linq.SelectMany", () => either.SelectMany(flatMapEitherAsync));
            yield return ("Either Linq.SelectMany(result)", () => either.SelectMany(flatMapEitherAsync, (x, y) => x + y));
        }
    }
}
