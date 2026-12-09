namespace Tegl.Optional.Async
{
    public static partial class OptionTaskExtensions
    {
        // CombineAsync: tasks of independent options into one option, through a selector. It waits for every task (like
        // Task.WhenAll), so no task is left running unobserved when an earlier one returns an exceptional value; it neither
        // starts nor cancels them. Outcome precedence: a faulted task faults the result with every input fault (like
        // Task.WhenAll); otherwise a canceled task cancels it; otherwise the first exceptional value in tuple order;
        // otherwise the selector's result. A throwing selector faults the result (an OperationCanceledException cancels it).

        /// <summary>
        /// Waits for two tasks of independent optionals and combines them into one, using a selector on their values.
        /// </summary>
        /// <remarks>
        /// Every task is awaited, even after one returns an exceptional value. If a task faults, the returned task faults
        /// with every input fault, like <see cref="Task.WhenAll(Task[])"/>; otherwise, if a task is canceled, the returned
        /// task is canceled; otherwise the first exceptional value in tuple order wins.
        /// </remarks>
        /// <typeparam name="T1">The type of the first value.</typeparam>
        /// <typeparam name="T2">The type of the second value.</typeparam>
        /// <typeparam name="TResult">The type of the result.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <param name="tasks">The tasks, already started.</param>
        /// <param name="selector">The function combining the values; it runs only if every optional has a value.</param>
        /// <param name="executeOnCapturedContext">Whether the selector runs on the captured synchronization context.</param>
        /// <returns>A task producing the selector's result, or the first exceptional value in tuple order.</returns>
        /// <example>
        /// <code>
        /// var profile = await (GetUserAsync(id), GetOrdersAsync(id)).CombineAsync((user, orders) => new Profile(user, orders));
        /// </code>
        /// </example>
        public static Task<Option<TResult, TException>> CombineAsync<T1, T2, TResult, TException>(
            this (Task<Option<T1, TException>>, Task<Option<T2, TException>>) tasks,
            Func<T1, T2, TResult> selector,
            bool executeOnCapturedContext = false)
        {
            ArgumentNullException.ThrowIfNull(tasks.Item1, nameof(tasks));
            ArgumentNullException.ThrowIfNull(tasks.Item2, nameof(tasks));
            ArgumentNullException.ThrowIfNull(selector);
            return WhenAll(
                Task.WhenAll(tasks.Item1, tasks.Item2),
                (tasks, selector),
                static state => (state.tasks.Item1.Result, state.tasks.Item2.Result).Combine(state.selector),
                executeOnCapturedContext);
        }

        /// <summary>
        /// Waits for three tasks of independent optionals and combines them into one, using a selector on their values.
        /// </summary>
        /// <remarks>
        /// Every task is awaited, even after one returns an exceptional value. If a task faults, the returned task faults
        /// with every input fault, like <see cref="Task.WhenAll(Task[])"/>; otherwise, if a task is canceled, the returned
        /// task is canceled; otherwise the first exceptional value in tuple order wins.
        /// </remarks>
        /// <typeparam name="T1">The type of the first value.</typeparam>
        /// <typeparam name="T2">The type of the second value.</typeparam>
        /// <typeparam name="T3">The type of the third value.</typeparam>
        /// <typeparam name="TResult">The type of the result.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <param name="tasks">The tasks, already started.</param>
        /// <param name="selector">The function combining the values; it runs only if every optional has a value.</param>
        /// <param name="executeOnCapturedContext">Whether the selector runs on the captured synchronization context.</param>
        /// <returns>A task producing the selector's result, or the first exceptional value in tuple order.</returns>
        public static Task<Option<TResult, TException>> CombineAsync<T1, T2, T3, TResult, TException>(
            this (Task<Option<T1, TException>>, Task<Option<T2, TException>>, Task<Option<T3, TException>>) tasks,
            Func<T1, T2, T3, TResult> selector,
            bool executeOnCapturedContext = false)
        {
            ArgumentNullException.ThrowIfNull(tasks.Item1, nameof(tasks));
            ArgumentNullException.ThrowIfNull(tasks.Item2, nameof(tasks));
            ArgumentNullException.ThrowIfNull(tasks.Item3, nameof(tasks));
            ArgumentNullException.ThrowIfNull(selector);
            return WhenAll(
                Task.WhenAll(tasks.Item1, tasks.Item2, tasks.Item3),
                (tasks, selector),
                static state => (state.tasks.Item1.Result, state.tasks.Item2.Result, state.tasks.Item3.Result).Combine(state.selector),
                executeOnCapturedContext);
        }

        /// <summary>
        /// Waits for four tasks of independent optionals and combines them into one, using a selector on their values.
        /// </summary>
        /// <remarks>
        /// Every task is awaited, even after one returns an exceptional value. If a task faults, the returned task faults
        /// with every input fault, like <see cref="Task.WhenAll(Task[])"/>; otherwise, if a task is canceled, the returned
        /// task is canceled; otherwise the first exceptional value in tuple order wins.
        /// </remarks>
        /// <typeparam name="T1">The type of the first value.</typeparam>
        /// <typeparam name="T2">The type of the second value.</typeparam>
        /// <typeparam name="T3">The type of the third value.</typeparam>
        /// <typeparam name="T4">The type of the fourth value.</typeparam>
        /// <typeparam name="TResult">The type of the result.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <param name="tasks">The tasks, already started.</param>
        /// <param name="selector">The function combining the values; it runs only if every optional has a value.</param>
        /// <param name="executeOnCapturedContext">Whether the selector runs on the captured synchronization context.</param>
        /// <returns>A task producing the selector's result, or the first exceptional value in tuple order.</returns>
        public static Task<Option<TResult, TException>> CombineAsync<T1, T2, T3, T4, TResult, TException>(
            this (Task<Option<T1, TException>>, Task<Option<T2, TException>>, Task<Option<T3, TException>>, Task<Option<T4, TException>>) tasks,
            Func<T1, T2, T3, T4, TResult> selector,
            bool executeOnCapturedContext = false)
        {
            ArgumentNullException.ThrowIfNull(tasks.Item1, nameof(tasks));
            ArgumentNullException.ThrowIfNull(tasks.Item2, nameof(tasks));
            ArgumentNullException.ThrowIfNull(tasks.Item3, nameof(tasks));
            ArgumentNullException.ThrowIfNull(tasks.Item4, nameof(tasks));
            ArgumentNullException.ThrowIfNull(selector);
            return WhenAll(
                Task.WhenAll(tasks.Item1, tasks.Item2, tasks.Item3, tasks.Item4),
                (tasks, selector),
                static state => (state.tasks.Item1.Result, state.tasks.Item2.Result, state.tasks.Item3.Result, state.tasks.Item4.Result).Combine(state.selector),
                executeOnCapturedContext);
        }

        // Waits for `all`, then completes the result: every input fault, else canceled, else combine(state). An async
        // method could only fault with the first input fault, so the result comes from a TaskCompletionSource.
        private static Task<TResult> WhenAll<TState, TResult>(Task all, TState state, Func<TState, TResult> combine, bool executeOnCapturedContext)
        {
            var completion = new TaskCompletionSource<TResult>();
            _ = Complete(all, state, combine, executeOnCapturedContext, completion);
            return completion.Task;

            [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "TAP: a throwing selector is reported through the returned task.")]
            static async Task Complete(Task all, TState state, Func<TState, TResult> combine, bool executeOnCapturedContext, TaskCompletionSource<TResult> completion)
            {
                var options = ConfigureAwaitOptions.SuppressThrowing;
                if (executeOnCapturedContext) options |= ConfigureAwaitOptions.ContinueOnCapturedContext;
                await all.ConfigureAwait(options);

                if (all.IsFaulted)
                {
                    completion.SetException(all.Exception!.InnerExceptions);
                    return;
                }

                if (all.IsCanceled)
                {
                    // Keep the canceled input's token, as awaiting it would (Task.WhenAll carries it over).
                    completion.SetCanceled(new TaskCanceledException(all).CancellationToken);
                    return;
                }

                try
                {
                    completion.SetResult(combine(state));
                }
                catch (OperationCanceledException exception)
                {
                    completion.SetCanceled(exception.CancellationToken);
                }
                catch (Exception exception)
                {
                    completion.SetException(exception);
                }
            }
        }
    }
}
