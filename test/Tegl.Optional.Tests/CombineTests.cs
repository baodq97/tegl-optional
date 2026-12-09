using System.Collections;
using System.Threading;
using Tegl.Optional.Async;
using Tegl.Optional.Async.Tests;
using Tegl.Optional.Collections;

namespace Tegl.Optional.Tests
{
    // Combine, CombineAsync and Partition. The async error contract of CombineAsync (null arguments, throwing selector,
    // faulted and canceled tasks in every position) is covered by AsyncErrorContractTests.
    [TestClass]
    public class CombineTests
    {
        private static readonly Option<int, string> One = 1;
        private static readonly Option<string, string> Two = Option.Some<string, string>("two"); // "two" alone is ambiguous (CS0457)
        private static readonly int[] PartitionedValues = [1, 2, 3];
        private static readonly string[] PartitionedExceptions = ["a", "b"];
        private static readonly Option<double, string> Three = 3.0;
        private static readonly Option<bool, string> Four = true;

        private static string Join2(int a, string b) => $"{a}|{b}";

        private static string Join3(int a, string b, double c) => $"{a}|{b}|{c.ToString(CultureInfo.InvariantCulture)}";

        private static string Join4(int a, string b, double c, bool d) => $"{a}|{b}|{c.ToString(CultureInfo.InvariantCulture)}|{d}";

        [TestMethod]
        public void Combine_AllValues_RunsTheSelectorOnce()
        {
            var calls = 0;
            Assert.AreEqual(Option.Some<string, string>("1|two"), (One, Two).Combine((a, b) => { calls++; return Join2(a, b); }));
            Assert.AreEqual(Option.Some<string, string>("1|two|3"), (One, Two, Three).Combine(Join3));
            Assert.AreEqual(Option.Some<string, string>("1|two|3|True"), (One, Two, Three, Four).Combine(Join4));
            Assert.AreEqual(1, calls);
        }

        [TestMethod]
        public void Combine_EachPositionFailing_ReturnsItsExceptionWithoutRunningTheSelector()
        {
            var calls = 0;
            string Count(int a, string b, double c, bool d)
            {
                calls++;
                return "";
            }

            Assert.AreEqual(Option.None<string, string>("e1"), (Option.None<int, string>("e1"), Two, Three, Four).Combine(Count));
            Assert.AreEqual(Option.None<string, string>("e2"), (One, Option.None<string, string>("e2"), Three, Four).Combine(Count));
            Assert.AreEqual(Option.None<string, string>("e3"), (One, Two, Option.None<double, string>("e3"), Four).Combine(Count));
            Assert.AreEqual(Option.None<string, string>("e4"), (One, Two, Three, Option.None<bool, string>("e4")).Combine(Count));
            Assert.AreEqual(Option.None<string, string>("e2"), (One, Option.None<string, string>("e2")).Combine(Join2));
            Assert.AreEqual(Option.None<string, string>("e3"), (One, Two, Option.None<double, string>("e3")).Combine(Join3));
            Assert.AreEqual(0, calls);
        }

        [TestMethod]
        public void Combine_SeveralFailing_FirstInTupleOrderWins()
        {
            Assert.AreEqual(Option.None<string, string>("e2"), (One, Option.None<string, string>("e2"), Option.None<double, string>("e3")).Combine(Join3));
            Assert.AreEqual(Option.None<string, string>("e1"), (Option.None<int, string>("e1"), Option.None<string, string>("e2")).Combine(Join2));
        }

        [TestMethod]
        public void Combine_DefaultOptionsAndUnionConversions()
        {
            // default is the exceptional case with a default exceptional value.
            Assert.AreEqual(Option.None<string, string>(null!), (default(Option<int, string>), Two).Combine(Join2));

            Option<int, string> parsed = 5;
            Option<int, string> failed = "bad";
            Assert.AreEqual(Option.Some<int, string>(5), (parsed, parsed).Combine(Math.Min));
            Assert.AreEqual(Option.None<int, string>("bad"), (parsed, failed).Combine(Math.Max));
        }

        [TestMethod]
        public void Combine_NullSelector_Throws()
        {
            Assert.ThrowsExactly<ArgumentNullException>(() => (One, Two).Combine((Func<int, string, string>)null!));
            Assert.ThrowsExactly<ArgumentNullException>(() => (One, Two, Three).Combine((Func<int, string, double, string>)null!));
            Assert.ThrowsExactly<ArgumentNullException>(() => (One, Two, Three, Four).Combine((Func<int, string, double, bool, string>)null!));
        }

        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public async Task CombineAsync_CombinesLikeCombine(bool pending)
        {
            var tasks = new TaskSource(pending);
            var both = tasks.Start(() => (tasks.Of(One), tasks.Of(Two)).CombineAsync(Join2));
            var three = tasks.Start(() => (tasks.Of(One), tasks.Of(Two), tasks.Of(Three)).CombineAsync(Join3));
            var four = tasks.Start(() => (tasks.Of(One), tasks.Of(Option.None<string, string>("e2")), tasks.Of(Three), tasks.Of(Option.None<bool, string>("e4"))).CombineAsync(Join4));

            Assert.AreEqual(Option.Some<string, string>("1|two"), await ((Task<Option<string, string>>)both).ConfigureAwait(false));
            Assert.AreEqual(Option.Some<string, string>("1|two|3"), await ((Task<Option<string, string>>)three).ConfigureAwait(false));
            Assert.AreEqual(Option.None<string, string>("e2"), await ((Task<Option<string, string>>)four).ConfigureAwait(false));
        }

        [TestMethod]
        public async Task CombineAsync_AnEarlyExceptionalValueStillWaitsForEveryTask()
        {
            var later = new TaskCompletionSource<Option<string, string>>(TaskCreationOptions.RunContinuationsAsynchronously);
            var combined = (Task.FromResult(Option.None<int, string>("early")), later.Task).CombineAsync(Join2);
            await Task.Yield();
            Assert.IsFalse(combined.IsCompleted);

            later.SetResult(Two);
            Assert.AreEqual(Option.None<string, string>("early"), await combined.ConfigureAwait(false));
        }

        [TestMethod]
        public async Task CombineAsync_ALaterFaultWinsOverAnEarlierExceptionalValue()
        {
            var fault1 = new InvalidOperationException("first");
            var fault2 = new FormatException("second");
            var later1 = new TaskCompletionSource<Option<string, string>>(TaskCreationOptions.RunContinuationsAsynchronously);
            var later2 = new TaskCompletionSource<Option<double, string>>(TaskCreationOptions.RunContinuationsAsynchronously);
            var combined = (Task.FromResult(Option.None<int, string>("early")), later1.Task, later2.Task).CombineAsync(Join3);
            Assert.IsFalse(combined.IsCompleted);

            later1.SetException(fault1);
            later2.SetException(fault2);
            await Task.WhenAny(combined).ConfigureAwait(false);

            // Every input fault is kept, like Task.WhenAll; await throws the first.
            Assert.IsTrue(combined.IsFaulted);
            CollectionAssert.AreEqual(new Exception[] { fault1, fault2 }, combined.Exception!.InnerExceptions.ToArray());
            Assert.AreSame(fault1, await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => combined).ConfigureAwait(false));
        }

        [TestMethod]
        public async Task CombineAsync_FaultsAreInTupleOrderWhateverOrderTheyHappen()
        {
            // Synchronous continuations make the completion order exact: the last task faults first. Task.WhenAll on
            // tasks of different types records faults in completion order (.NET 9+), which used to leak through.
            var fault2 = new InvalidOperationException("second");
            var fault3 = new FormatException("third");
            var task2 = new TaskCompletionSource<Option<string, string>>();
            var task3 = new TaskCompletionSource<Option<double, string>>();
            var combined = (Task.FromResult(One), task2.Task, task3.Task).CombineAsync(Join3);

            task3.SetException(fault3);
            task2.SetException(fault2);
            await Task.WhenAny(combined).ConfigureAwait(false);

            CollectionAssert.AreEqual(new Exception[] { fault2, fault3 }, combined.Exception!.InnerExceptions.ToArray());
        }

        [TestMethod]
        public async Task CombineAsync_TheFirstCanceledTaskInTupleOrderGivesTheToken()
        {
            using var first = new CancellationTokenSource();
            using var second = new CancellationTokenSource();
            await first.CancelAsync().ConfigureAwait(false);
            await second.CancelAsync().ConfigureAwait(false);
            var task1 = new TaskCompletionSource<Option<int, string>>();
            var task2 = new TaskCompletionSource<Option<string, string>>();
            var combined = (task1.Task, task2.Task).CombineAsync(Join2);

            task2.SetCanceled(second.Token);
            task1.SetCanceled(first.Token);
            await Task.WhenAny(combined).ConfigureAwait(false);

            var exception = await Assert.ThrowsExactlyAsync<TaskCanceledException>(() => combined).ConfigureAwait(false);
            Assert.AreEqual(first.Token, exception.CancellationToken);
        }

        [TestMethod]
        public async Task CombineAsync_ACancellationWinsOverAnExceptionalValueAndLosesToAFault()
        {
            using var cts = new CancellationTokenSource();
            await cts.CancelAsync().ConfigureAwait(false);
            var canceled = Task.FromCanceled<Option<string, string>>(cts.Token);
            var faulted = Task.FromException<Option<double, string>>(new FormatException());
            var error = Task.FromResult(Option.None<int, string>("e"));

            var cancelTask = (error, canceled).CombineAsync(Join2);
            await Task.WhenAny(cancelTask).ConfigureAwait(false);
            Assert.IsTrue(cancelTask.IsCanceled);

            // The input's token is kept, so `catch (OperationCanceledException e) when (e.CancellationToken == token)` works.
            var thrown = await Assert.ThrowsExactlyAsync<TaskCanceledException>(() => cancelTask).ConfigureAwait(false);
            Assert.AreEqual(cts.Token, thrown.CancellationToken);

            var faultTask = (error, canceled, faulted).CombineAsync(Join3);
            await Task.WhenAny(faultTask).ConfigureAwait(false);
            Assert.IsTrue(faultTask.IsFaulted);
        }

        [TestMethod]
        public async Task CombineAsync_AnInputFaultedWithACancellationExceptionStaysAFault()
        {
            var oce = new OperationCanceledException();
            var combined = (Task.FromResult(One), Task.FromException<Option<string, string>>(oce)).CombineAsync(Join2);
            await Task.WhenAny(combined).ConfigureAwait(false);
            Assert.IsTrue(combined.IsFaulted);
            Assert.AreSame(oce, combined.Exception!.InnerException);
        }

        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public async Task CombineAsync_PostsToTheCapturedContextOnlyWhenAsked(bool executeOnCapturedContext)
        {
            var context = new TestSynchronizationContext();
            var later = new TaskCompletionSource<Option<string, string>>(TaskCreationOptions.RunContinuationsAsynchronously);
            var previous = SynchronizationContext.Current;
            Task<Option<string, string>> combined;
            SynchronizationContext.SetSynchronizationContext(context);
            try
            {
                combined = (Task.FromResult(One), later.Task).CombineAsync(Join2, executeOnCapturedContext);
            }
            finally
            {
                SynchronizationContext.SetSynchronizationContext(previous);
            }

            later.SetResult(Two);
            Assert.AreEqual(Option.Some<string, string>("1|two"), await combined.ConfigureAwait(false));
            Assert.AreEqual(executeOnCapturedContext, context.Called > 0);
        }

        [TestMethod]
        public void Partition_SplitsInOrder()
        {
            Option<int, string>[] options = [1, "a", 2, "b", 3];
            foreach (var source in Sources(options))
            {
                var (values, exceptions) = source.Partition();
                CollectionAssert.AreEqual(PartitionedValues, values.ToArray());
                CollectionAssert.AreEqual(PartitionedExceptions, exceptions.ToArray());
            }
        }

        [TestMethod]
        public void Partition_EmptySides_ShareArrayEmpty()
        {
            Option<int, string>[] values = [1, 2];
            Option<int, string>[] errors = ["a"];
            foreach (var source in Sources(values))
            {
                Assert.AreSame(Array.Empty<string>(), source.Partition().Exceptions);
            }

            foreach (var source in Sources(errors))
            {
                Assert.AreSame(Array.Empty<int>(), source.Partition().Values);
            }

            foreach (var source in Sources(Array.Empty<Option<int, string>>()))
            {
                var (v, e) = source.Partition();
                Assert.AreSame(Array.Empty<int>(), v);
                Assert.AreSame(Array.Empty<string>(), e);
            }
        }

        [TestMethod]
        public void Partition_EnumeratesALazySourceOnce()
        {
            var source = new OnceEnumerable([1, "a", 2]);
            var (values, exceptions) = source.Partition();
            Assert.AreEqual(2, values.Count);
            Assert.AreEqual(1, exceptions.Count);
            Assert.ThrowsExactly<InvalidOperationException>(() => source.GetEnumerator());
        }

        [TestMethod]
        public void Partition_ArraysAndListsGetExactSizeArrays()
        {
            Option<int, string>[] options = [1, "a", 2];
            foreach (var source in new IEnumerable<Option<int, string>>[] { options, new List<Option<int, string>>(options) })
            {
                var (values, exceptions) = source.Partition();
                Assert.IsInstanceOfType<int[]>(values);
                Assert.IsInstanceOfType<string[]>(exceptions);
                Assert.AreEqual(2, ((int[])values).Length);
            }
        }

        [TestMethod]
        public void Partition_NullSource_Throws() =>
            Assert.ThrowsExactly<ArgumentNullException>(() => ((IEnumerable<Option<int, string>>)null!).Partition());

        private static IEnumerable<IEnumerable<Option<int, string>>> Sources(Option<int, string>[] options)
        {
            yield return options;
            yield return new List<Option<int, string>>(options);
            yield return options.Select(o => o);
        }

        // Throws if enumerated twice.
        private sealed class OnceEnumerable(Option<int, string>[] items) : IEnumerable<Option<int, string>>
        {
            private bool enumerated;

            public IEnumerator<Option<int, string>> GetEnumerator()
            {
                if (enumerated) throw new InvalidOperationException("enumerated twice");
                enumerated = true;
                return ((IEnumerable<Option<int, string>>)items).GetEnumerator();
            }

            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }
    }
}
