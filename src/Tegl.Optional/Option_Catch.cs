using System.Threading;
using Tegl.Optional.Async;

namespace Tegl.Optional
{
    public static partial class Option
    {
        /// <summary>
        /// Runs an operation and turns the exceptions of a named type into an exceptional value.
        /// Any other exception propagates, and an <see cref="OperationCanceledException"/> is never caught,
        /// even when <typeparamref name="TCaught"/> is <see cref="Exception"/>.
        /// </summary>
        /// <remarks>
        /// Only the exception itself is checked: a cancellation wrapped in another exception (such as the
        /// <see cref="AggregateException"/> thrown by <see cref="Task{TResult}.Result"/>) is an ordinary exception.
        /// </remarks>
        /// <typeparam name="T">The type of the operation's result.</typeparam>
        /// <typeparam name="TCaught">The type of the exceptions to catch; derived types are caught too.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <param name="operation">The operation to run.</param>
        /// <param name="map">Turns a caught exception into the exceptional value. If it throws, that exception propagates.</param>
        /// <returns>The operation's result, or the mapped exception.</returns>
        /// <example>
        /// <code>
        /// var port = Option.Catch(() => int.Parse(text, CultureInfo.InvariantCulture), (FormatException ex) => "not a number");
        /// </code>
        /// </example>
        public static Option<T, TException> Catch<T, TCaught, TException>(Func<T> operation, Func<TCaught, TException> map)
            where TCaught : Exception
        {
            ArgumentNullException.ThrowIfNull(operation);
            ArgumentNullException.ThrowIfNull(map);

            try
            {
                return Some<T, TException>(operation());
            }
            catch (TCaught exception) when (exception is not OperationCanceledException)
            {
                return None<T, TException>(map(exception));
            }
        }

        /// <summary>
        /// Runs an operation and lets a classifier decide which exceptions become an exceptional value:
        /// Some(error) handles the exception, None rethrows it unchanged.
        /// An <see cref="OperationCanceledException"/> is never passed to the classifier.
        /// </summary>
        /// <remarks>
        /// Only the exception itself is checked: a cancellation wrapped in another exception (such as the
        /// <see cref="AggregateException"/> thrown by <see cref="Task{TResult}.Result"/>) is an ordinary exception.
        /// </remarks>
        /// <typeparam name="T">The type of the operation's result.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <param name="operation">The operation to run.</param>
        /// <param name="classify">Returns the exceptional value for an exception to handle, or None to rethrow it.
        /// It runs in the catch block, not an exception filter, so if it throws, that exception propagates.</param>
        /// <returns>The operation's result, or the classified exception.</returns>
        /// <example>
        /// <code>
        /// var config = Option.CatchWhen(() => File.ReadAllText(path), ex => ex switch
        /// {
        ///     FileNotFoundException => "missing",
        ///     UnauthorizedAccessException => "denied",
        ///     _ => Option.None&lt;string&gt;(),
        /// });
        /// </code>
        /// </example>
        [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "Exceptions the classifier declines are rethrown.")]
        public static Option<T, TException> CatchWhen<T, TException>(Func<T> operation, Func<Exception, Option<TException>> classify)
        {
            ArgumentNullException.ThrowIfNull(operation);
            ArgumentNullException.ThrowIfNull(classify);

            try
            {
                return Some<T, TException>(operation());
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                if (classify(exception).TryGetValue(out var error)) return None<T, TException>(error);
                throw;
            }
        }

        /// <summary>
        /// Runs an asynchronous operation and turns the exceptions of a named type into an exceptional value.
        /// Any other exception faults the returned task. An <see cref="OperationCanceledException"/> is never caught,
        /// even when <typeparamref name="TCaught"/> is <see cref="Exception"/>: it cancels the returned task.
        /// </summary>
        /// <remarks>
        /// Following the Task-based Asynchronous Pattern, a null argument throws from the call; everything else,
        /// including an operation that throws before returning its task or returns a null task, is reported through
        /// the returned task. If <paramref name="cancellationToken"/> is already canceled, the operation is not invoked.
        /// An <see cref="System.Net.Http.HttpClient"/> timeout is an <see cref="OperationCanceledException"/> too:
        /// translate it inside the operation to catch it. Only the exception itself is checked: a cancellation wrapped
        /// in another exception (such as an <see cref="AggregateException"/>) is an ordinary exception.
        /// The mapper runs on any thread: the synchronization context is not captured.
        /// </remarks>
        /// <typeparam name="T">The type of the operation's result.</typeparam>
        /// <typeparam name="TCaught">The type of the exceptions to catch; derived types are caught too.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <param name="operation">The operation to run. It receives <paramref name="cancellationToken"/>.</param>
        /// <param name="map">Turns a caught exception into the exceptional value. If it throws, the returned task faults.</param>
        /// <param name="cancellationToken">The token passed to the operation.</param>
        /// <returns>A task producing the operation's result, or the mapped exception.</returns>
        /// <example>
        /// <code>
        /// var fees = await Option.CatchAsync(
        ///     ct => http.GetFromJsonAsync&lt;Fee[]&gt;(url, ct),
        ///     (HttpRequestException ex) => new Error("Fees.Unavailable"),
        ///     cancellationToken);
        /// </code>
        /// </example>
        [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "TAP: a synchronous throw from the operation is reported through the returned task.")]
        public static Task<Option<T, TException>> CatchAsync<T, TCaught, TException>(
            Func<CancellationToken, Task<T>> operation,
            Func<TCaught, TException> map,
            CancellationToken cancellationToken = default)
            where TCaught : Exception
        {
            ArgumentNullException.ThrowIfNull(operation);
            ArgumentNullException.ThrowIfNull(map);

            if (cancellationToken.IsCancellationRequested) return Task.FromCanceled<Option<T, TException>>(cancellationToken);

            Task<T>? task;
            try
            {
                task = operation(cancellationToken);
            }
            catch (Exception exception)
            {
                task = Task.FromException<T>(exception); // classified below, like a task that faults later
            }

            if (task is null) return TaskGuard.FromException<Option<T, TException>>(TaskGuard.NullTask(nameof(operation)));
            if (TaskGuard.TryGetResult(task, out var value)) return Task.FromResult(Some<T, TException>(value));
            return CatchCore(task, map);

            static async Task<Option<T, TException>> CatchCore(Task<T> task, Func<TCaught, TException> map)
            {
                try
                {
                    return Some<T, TException>(await task.ConfigureAwait(continueOnCapturedContext: false));
                }
                catch (TCaught exception) when (exception is not OperationCanceledException)
                {
                    return None<T, TException>(map(exception));
                }
            }
        }

        /// <summary>
        /// Runs an asynchronous operation and lets a classifier decide which exceptions become an exceptional value:
        /// Some(error) handles the exception, None faults the returned task with it, unchanged.
        /// An <see cref="OperationCanceledException"/> is never passed to the classifier: it cancels the returned task.
        /// </summary>
        /// <remarks>
        /// Following the Task-based Asynchronous Pattern, a null argument throws from the call; everything else,
        /// including an operation that throws before returning its task or returns a null task, is reported through
        /// the returned task. If <paramref name="cancellationToken"/> is already canceled, the operation is not invoked.
        /// Only the exception itself is checked: a cancellation wrapped in another exception (such as an
        /// <see cref="AggregateException"/>) is an ordinary exception.
        /// The classifier runs on any thread: the synchronization context is not captured.
        /// </remarks>
        /// <typeparam name="T">The type of the operation's result.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <param name="operation">The operation to run. It receives <paramref name="cancellationToken"/>.</param>
        /// <param name="classify">Returns the exceptional value for an exception to handle, or None to rethrow it.
        /// It runs in the catch block, not an exception filter, so if it throws, the returned task faults with that exception.</param>
        /// <param name="cancellationToken">The token passed to the operation.</param>
        /// <returns>A task producing the operation's result, or the classified exception.</returns>
        /// <example>
        /// <code>
        /// var response = await Option.CatchWhenAsync(ct => client.SendAsync(request, ct), ex => ex switch
        /// {
        ///     HttpRequestException { StatusCode: HttpStatusCode.NotFound } => new Error("NotFound"),
        ///     HttpRequestException => new Error("Unavailable"),
        ///     _ => Option.None&lt;Error&gt;(),
        /// }, cancellationToken);
        /// </code>
        /// </example>
        [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "TAP: a synchronous throw from the operation is reported through the returned task; declined exceptions are rethrown.")]
        public static Task<Option<T, TException>> CatchWhenAsync<T, TException>(
            Func<CancellationToken, Task<T>> operation,
            Func<Exception, Option<TException>> classify,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(operation);
            ArgumentNullException.ThrowIfNull(classify);

            if (cancellationToken.IsCancellationRequested) return Task.FromCanceled<Option<T, TException>>(cancellationToken);

            Task<T>? task;
            try
            {
                task = operation(cancellationToken);
            }
            catch (Exception exception)
            {
                task = Task.FromException<T>(exception); // classified below, like a task that faults later
            }

            if (task is null) return TaskGuard.FromException<Option<T, TException>>(TaskGuard.NullTask(nameof(operation)));
            if (TaskGuard.TryGetResult(task, out var value)) return Task.FromResult(Some<T, TException>(value));
            return CatchWhenCore(task, classify);

            static async Task<Option<T, TException>> CatchWhenCore(Task<T> task, Func<Exception, Option<TException>> classify)
            {
                try
                {
                    return Some<T, TException>(await task.ConfigureAwait(continueOnCapturedContext: false));
                }
                catch (Exception exception) when (exception is not OperationCanceledException)
                {
                    if (classify(exception).TryGetValue(out var error)) return None<T, TException>(error);
                    throw;
                }
            }
        }
    }
}
