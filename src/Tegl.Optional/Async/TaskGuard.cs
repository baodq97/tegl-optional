using System.Runtime.ExceptionServices;

namespace Tegl.Optional.Async
{
    /// <summary>
    /// Runs user delegates on the synchronous fast paths of the async combinators and turns their failures into tasks,
    /// so a fast path reports errors exactly like an <see langword="async"/> method: a throwing delegate or a null task
    /// faults the returned task, and an <see cref="OperationCanceledException"/> cancels it.
    /// </summary>
    internal static class TaskGuard
    {
        private const string CatchJustification = "TAP: after argument validation, every error is reported through the returned task (see FromException).";

        public static Task<T> NotNull<T>(Task<T>? task, string delegateName) => task ?? throw NullTask(delegateName);

        // The result of a task that already completed successfully; false (never blocking) for any other task.
        public static bool TryGetResult<T>(Task<T> task, [MaybeNullWhen(false)] out T result)
        {
            if (task.IsCompletedSuccessfully)
            {
                result = task.Result;
                return true;
            }

            result = default;
            return false;
        }

        [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = CatchJustification)]
        public static bool TryInvoke<T, TResult>(Func<T, TResult> func, T arg, [MaybeNullWhen(false)] out TResult result, [NotNullWhen(false)] out Exception? exception)
        {
            try
            {
                result = func(arg);
                exception = null;
                return true;
            }
            catch (Exception e)
            {
                result = default;
                exception = e;
                return false;
            }
        }

        [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = CatchJustification)]
        public static bool TryInvoke<TResult>(Func<TResult> func, [MaybeNullWhen(false)] out TResult result, [NotNullWhen(false)] out Exception? exception)
        {
            try
            {
                result = func();
                exception = null;
                return true;
            }
            catch (Exception e)
            {
                result = default;
                exception = e;
                return false;
            }
        }

        [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = CatchJustification)]
        public static bool TryInvoke<T>(Action<T> action, T arg, [NotNullWhen(false)] out Exception? exception)
        {
            try
            {
                action(arg);
                exception = null;
                return true;
            }
            catch (Exception e)
            {
                exception = e;
                return false;
            }
        }

        [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = CatchJustification)]
        public static bool TryInvoke(Action action, [NotNullWhen(false)] out Exception? exception)
        {
            try
            {
                action();
                exception = null;
                return true;
            }
            catch (Exception e)
            {
                exception = e;
                return false;
            }
        }

        // Like TryInvoke, and a null task counts as a failure (InvalidOperationException).
        public static bool TryInvokeTask<T, TTask>(Func<T, TTask> func, T arg, string delegateName, [NotNullWhen(true)] out TTask? task, [NotNullWhen(false)] out Exception? exception)
            where TTask : Task
        {
            if (!TryInvoke(func, arg, out task, out exception)) return false;
            if (task is not null) return true;
            exception = NullTask(delegateName);
            return false;
        }

        public static bool TryInvokeTask<TTask>(Func<TTask> func, string delegateName, [NotNullWhen(true)] out TTask? task, [NotNullWhen(false)] out Exception? exception)
            where TTask : Task
        {
            if (!TryInvoke(func, out task, out exception)) return false;
            if (task is not null) return true;
            exception = NullTask(delegateName);
            return false;
        }

        // Runs a synchronous combinator on a completed receiver: `state` carries its arguments, so `func` can be a static lambda.
        [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = CatchJustification)]
        public static Task<TResult> Run<TState, TResult>(Func<TState, TResult> func, TState state)
        {
            try
            {
                return Task.FromResult(func(state));
            }
            catch (Exception e)
            {
                return FromException<TResult>(e);
            }
        }

        // Run for a synchronous combinator without a result.
        [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = CatchJustification)]
        public static Task RunAction<TState>(Action<TState> action, TState state)
        {
            try
            {
                action(state);
                return Task.CompletedTask;
            }
            catch (Exception e)
            {
                return FromException(e);
            }
        }

        // Run for Option<T> results: None comes from the cache.
        [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = CatchJustification)]
        public static Task<Option<T>> RunMaybe<TState, T>(Func<TState, Option<T>> func, TState state)
        {
            try
            {
                return CompletedTask.From(func(state));
            }
            catch (Exception e)
            {
                return FromException<Option<T>>(e);
            }
        }

        // An async method that rethrows: the task ends exactly as if `exception` escaped an async method
        // (Canceled for an OperationCanceledException, Faulted otherwise), keeping the original stack trace.
        public static async Task<T> FromException<T>(Exception exception)
        {
            await Task.CompletedTask.ConfigureAwait(continueOnCapturedContext: false); // only to make this method async
            ExceptionDispatchInfo.Throw(exception);
            return default!;
        }

        public static async Task FromException(Exception exception)
        {
            await Task.CompletedTask.ConfigureAwait(false);
            ExceptionDispatchInfo.Throw(exception);
        }

        private static InvalidOperationException NullTask(string delegateName) =>
            new InvalidOperationException($"{delegateName} must not return a null task.");
    }
}
