using System.Net;
using System.Net.Http;
using System.Runtime.CompilerServices;
using System.Threading;

namespace Tegl.Optional.Tests
{
    // Option.Catch, CatchWhen, CatchAsync, CatchWhenAsync: only the named or classified exceptions become an exceptional
    // value; any OperationCanceledException is never caught; mapper and classifier bugs escape; the async versions follow
    // the TAP rule (null arguments throw from the call, everything else goes through the task).
    [TestClass]
    public class CatchTests
    {
        private sealed record Error(string Code);

        private static Option<Error> Classify(Exception exception) => exception switch
        {
            HttpRequestException { StatusCode: HttpStatusCode.NotFound } => new Error("NotFound"),
            HttpRequestException => new Error("Http"),
            FormatException => new Error("Format"),
            _ => Option.None<Error>(),
        };

        [TestMethod]
        public void Catch_ReturnsTheValueOrTheMappedException()
        {
            Assert.AreEqual(Option.Some<int, string>(42), Option.Catch(() => Parse("42"), (FormatException ex) => "bad"));
            Assert.AreEqual(Option.None<int, string>("bad"), Option.Catch(() => Parse("x"), (FormatException ex) => "bad"));
        }

        [TestMethod]
        public void Catch_CatchesDerivedTypesOnly()
        {
            // OverflowException derives from ArithmeticException; FormatException does not.
            Assert.AreEqual(Option.None<int, string>("arith"), Option.Catch(() => Parse("99999999999"), (ArithmeticException ex) => "arith"));
            Assert.ThrowsExactly<FormatException>(() => Option.Catch(() => Parse("x"), (ArithmeticException ex) => "arith"));
        }

        [TestMethod]
        public void Catch_NeverCatchesCancellation()
        {
            Assert.ThrowsExactly<OperationCanceledException>(() => Option.Catch<int, Exception, string>(() => throw new OperationCanceledException(), ex => "caught"));
            Assert.ThrowsExactly<TaskCanceledException>(() => Option.Catch<int, Exception, string>(() => throw new TaskCanceledException(), ex => "caught"));
            Assert.ThrowsExactly<OperationCanceledException>(() => Option.CatchWhen<int, string>(() => throw new OperationCanceledException(), ex => "caught"));
        }

        [TestMethod]
        public void Catch_AWrappedCancellationIsAnOrdinaryException()
        {
            // Documented: only the exception itself is checked. Blocking on a canceled task throws AggregateException.
            var canceled = Task.FromCanceled<int>(new CancellationToken(canceled: true));
            Assert.AreEqual(Option.None<int, string>("AggregateException"), Option.Catch(() => canceled.Result, (Exception ex) => ex.GetType().Name));
        }

        [TestMethod]
        public void Catch_MapperExceptionsEscape()
        {
            var bug = new InvalidOperationException("mapper bug");
            var thrown = Assert.ThrowsExactly<InvalidOperationException>(() => Option.Catch<int, FormatException, string>(() => Parse("x"), ex => throw bug));
            Assert.AreSame(bug, thrown);
        }

        [TestMethod]
        public void Catch_RunsTheMapperOnlyOnFailure()
        {
            var calls = 0;
            _ = Option.Catch(() => 1, (Exception ex) => calls++);
            Assert.AreEqual(0, calls);
        }

        [TestMethod]
        public void CatchWhen_HandlesWhatTheClassifierReturns()
        {
            Assert.AreEqual(Option.Some<int, Error>(42), Option.CatchWhen(() => Parse("42"), Classify));
            Assert.AreEqual(Option.None<int, Error>(new Error("Format")), Option.CatchWhen(() => Parse("x"), Classify));
            Assert.AreEqual(Option.None<int, Error>(new Error("NotFound")), Option.CatchWhen<int, Error>(() => throw new HttpRequestException("x", null, HttpStatusCode.NotFound), Classify));
            Assert.AreEqual(Option.None<int, Error>(new Error("Http")), Option.CatchWhen<int, Error>(() => throw new HttpRequestException("x"), Classify));
        }

        [TestMethod]
        public void CatchWhen_RethrowsDeclinedExceptionsUnchanged()
        {
            var original = new InvalidOperationException("declined");
            var thrown = Assert.ThrowsExactly<InvalidOperationException>(() => Option.CatchWhen<int, Error>(() => Throw(original), Classify));
            Assert.AreSame(original, thrown);
            Assert.Contains(nameof(Throw), thrown.StackTrace!);
        }

        [TestMethod]
        public void CatchWhen_ClassifierExceptionsEscape()
        {
            var bug = new InvalidOperationException("classifier bug");
            var thrown = Assert.ThrowsExactly<InvalidOperationException>(() => Option.CatchWhen<int, Error>(() => Parse("x"), ex => throw bug));
            Assert.AreSame(bug, thrown);
        }

        [TestMethod]
        public void CatchWhen_InfersTheErrorTypeFromASwitchLambda()
        {
            // Union conversions give the switch the natural type Option<Error>, so TException is inferred.
            var result = Option.CatchWhen(() => Parse("x"), ex => ex switch
            {
                FormatException => new Error("Format"),
                _ => Option.None<Error>(),
            });
            Assert.AreEqual(Option.None<int, Error>(new Error("Format")), result);
        }

        [TestMethod]
        public void NullArguments_Throw()
        {
            Assert.ThrowsExactly<ArgumentNullException>(() => Option.Catch<int, Exception, string>(null!, ex => ""));
            Assert.ThrowsExactly<ArgumentNullException>(() => Option.Catch<int, Exception, string>(() => 1, null!));
            Assert.ThrowsExactly<ArgumentNullException>(() => Option.CatchWhen<int, string>(null!, ex => ""));
            Assert.ThrowsExactly<ArgumentNullException>(() => Option.CatchWhen<int, string>(() => 1, null!));

            // Async: from the call, not through the task.
            Assert.ThrowsExactly<ArgumentNullException>(() => Option.CatchAsync<int, Exception, string>(null!, ex => ""));
            Assert.ThrowsExactly<ArgumentNullException>(() => Option.CatchAsync<int, Exception, string>(_ => Task.FromResult(1), null!));
            Assert.ThrowsExactly<ArgumentNullException>(() => Option.CatchWhenAsync<int, string>(null!, ex => ""));
            Assert.ThrowsExactly<ArgumentNullException>(() => Option.CatchWhenAsync<int, string>(_ => Task.FromResult(1), null!));
        }

        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public async Task CatchAsync_ReturnsTheValueOrTheMappedException(bool pending)
        {
            Assert.AreEqual(Option.Some<int, string>(1), await Option.CatchAsync(ct => Run(pending, () => 1), (HttpRequestException ex) => ex.Message).ConfigureAwait(false));
            Assert.AreEqual(Option.None<int, string>("down"), await Option.CatchAsync(ct => Run<int>(pending, () => throw new HttpRequestException("down")), (HttpRequestException ex) => ex.Message).ConfigureAwait(false));
            Assert.AreEqual(Option.None<int, Error>(new Error("NotFound")), await Option.CatchWhenAsync(ct => Run<int>(pending, () => throw new HttpRequestException("x", null, HttpStatusCode.NotFound)), Classify).ConfigureAwait(false));
        }

        [TestMethod]
        public async Task CatchAsync_ClassifiesAnOperationThatThrowsBeforeReturningItsTask()
        {
            Assert.AreEqual(Option.None<int, string>("down"), await Option.CatchAsync<int, HttpRequestException, string>(ct => throw new HttpRequestException("down"), ex => ex.Message).ConfigureAwait(false));
            Assert.AreEqual(Option.None<int, Error>(new Error("Http")), await Option.CatchWhenAsync<int, Error>(ct => throw new HttpRequestException("down"), Classify).ConfigureAwait(false));

            // Not caught: reported through the task, not thrown from the call.
            var task = Option.CatchAsync<int, HttpRequestException, string>(ct => throw new FormatException(), ex => ex.Message);
            await Assert.ThrowsExactlyAsync<FormatException>(() => task).ConfigureAwait(false);
            Assert.IsTrue(task.IsFaulted);
        }

        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public async Task CatchAsync_FaultsTheTaskWithOtherExceptionsUnchanged(bool pending)
        {
            var original = new InvalidOperationException("other");
            var catchTask = Option.CatchAsync(ct => Run<int>(pending, () => throw original), (HttpRequestException ex) => ex.Message);
            var classifyTask = Option.CatchWhenAsync(ct => Run<int>(pending, () => throw original), Classify);
            foreach (var task in new Task[] { catchTask, classifyTask })
            {
                await Task.WhenAny(task).ConfigureAwait(false);
                Assert.IsTrue(task.IsFaulted);
                Assert.AreSame(original, task.Exception!.InnerException);
            }
        }

        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public async Task CatchAsync_MapperAndClassifierExceptionsFaultTheTask(bool pending)
        {
            var bug = new InvalidOperationException("bug");
            var mapperTask = Option.CatchAsync<int, HttpRequestException, string>(ct => Run<int>(pending, () => throw new HttpRequestException()), ex => throw bug);
            var classifierTask = Option.CatchWhenAsync<int, string>(ct => Run<int>(pending, () => throw new HttpRequestException()), ex => throw bug);
            foreach (var task in new Task[] { mapperTask, classifierTask })
            {
                await Task.WhenAny(task).ConfigureAwait(false);
                Assert.IsTrue(task.IsFaulted);
                Assert.AreSame(bug, task.Exception!.InnerException);
            }
        }

        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public async Task CatchAsync_NeverCatchesCancellation(bool pending)
        {
            // Even with Exception as the caught type, and with the caller's token not canceled (an HttpClient timeout looks like this).
            var catchAll = Option.CatchAsync<int, Exception, string>(ct => Run<int>(pending, () => throw new TaskCanceledException("timeout", new TimeoutException())), ex => "caught");
            var classifyAll = Option.CatchWhenAsync<int, string>(ct => Run<int>(pending, () => throw new OperationCanceledException()), ex => "caught");
            foreach (var task in new Task[] { catchAll, classifyAll })
            {
                await Task.WhenAny(task).ConfigureAwait(false);
                Assert.IsTrue(task.IsCanceled);
            }
        }

        [TestMethod]
        public async Task CatchAsync_PassesTheTokenAndCancelsWithIt()
        {
            using var cts = new CancellationTokenSource();
            var seen = CancellationToken.None;
            var started = new TaskCompletionSource();
            var task = Option.CatchAsync(async ct =>
            {
                seen = ct;
                started.SetResult();
                await Task.Delay(Timeout.Infinite, ct).ConfigureAwait(false);
                return 1;
            }, (Exception ex) => "caught", cts.Token);
            await started.Task.ConfigureAwait(false);
            Assert.AreEqual(cts.Token, seen);
            await cts.CancelAsync().ConfigureAwait(false);
            await Task.WhenAny(task).ConfigureAwait(false);
            Assert.IsTrue(task.IsCanceled);
        }

        [TestMethod]
        public void CatchAsync_DoesNotInvokeTheOperationWhenTheTokenIsAlreadyCanceled()
        {
            using var cts = new CancellationTokenSource();
            cts.Cancel();
            var invoked = false;
            var catchTask = Option.CatchAsync(ct => { invoked = true; return Task.FromResult(1); }, (Exception ex) => "caught", cts.Token);
            var classifyTask = Option.CatchWhenAsync(ct => { invoked = true; return Task.FromResult(1); }, Classify, cts.Token);
            Assert.IsTrue(catchTask.IsCanceled);
            Assert.IsTrue(classifyTask.IsCanceled);
            Assert.IsFalse(invoked);
        }

        [TestMethod]
        public async Task CatchAsync_NullTaskFaultsTheTaskAndIsNotClassified()
        {
            var catchTask = Option.CatchAsync<int, Exception, string>(ct => null!, ex => "caught");
            var classifyTask = Option.CatchWhenAsync<int, string>(ct => null!, ex => "caught");
            foreach (var task in new Task[] { catchTask, classifyTask })
            {
                await Task.WhenAny(task).ConfigureAwait(false);
                Assert.IsTrue(task.IsFaulted);
                Assert.IsInstanceOfType<InvalidOperationException>(task.Exception!.InnerException);
            }
        }

        [TestMethod]
        public void CatchAsync_CompletesSynchronouslyOnACompletedTask()
        {
            Assert.IsTrue(Option.CatchAsync(ct => Task.FromResult(1), (Exception ex) => "x").IsCompletedSuccessfully);
            Assert.IsTrue(Option.CatchWhenAsync(ct => Task.FromResult(1), Classify).IsCompletedSuccessfully);
            Assert.IsTrue(Option.CatchAsync(ct => Task.FromException<int>(new FormatException()), (FormatException ex) => "x").IsCompletedSuccessfully);
        }

        private static int Parse(string text) => int.Parse(text, CultureInfo.InvariantCulture);

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static int Throw(Exception exception) => throw exception;

        // A task that runs `body` now (completed) or after a yield (pending).
        private static async Task<T> Run<T>(bool pending, Func<T> body)
        {
            if (pending) await Task.Yield();
            return body();
        }
    }
}
