namespace Tegl.Optional.Async
{
    public static partial class OptionTaskExtensions
    {
        // CombineAsync: tasks of independent options into one option, through a selector. It waits for every task (like
        // Task.WhenAll), so no task is left running unobserved when an earlier one returns an exceptional value; it neither
        // starts nor cancels them. Outcome precedence: a faulted task faults the result with every input fault, in
        // tuple order; otherwise a canceled task cancels it; otherwise the first exceptional value in tuple order;
        // otherwise the selector's result. A throwing selector faults the result (an OperationCanceledException cancels it).

        /// <summary>
        /// Waits for two tasks of independent optionals and combines them into one, using a selector on their values.
        /// </summary>
        /// <remarks>
        /// Every task is awaited, even after one returns an exceptional value. If a task faults, the returned task faults
        /// with every input fault in tuple order, so awaiting it throws the first task's fault; otherwise, if a task is
        /// canceled, the returned task is canceled; otherwise the first exceptional value in tuple order wins.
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
                static state => [state.tasks.Item1, state.tasks.Item2],
                static state => (state.tasks.Item1.Result, state.tasks.Item2.Result).Combine(state.selector),
                executeOnCapturedContext);
        }

        /// <summary>
        /// Waits for three tasks of independent optionals and combines them into one, using a selector on their values.
        /// </summary>
        /// <remarks>
        /// Every task is awaited, even after one returns an exceptional value. If a task faults, the returned task faults
        /// with every input fault in tuple order, so awaiting it throws the first task's fault; otherwise, if a task is
        /// canceled, the returned task is canceled; otherwise the first exceptional value in tuple order wins.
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
                static state => [state.tasks.Item1, state.tasks.Item2, state.tasks.Item3],
                static state => (state.tasks.Item1.Result, state.tasks.Item2.Result, state.tasks.Item3.Result).Combine(state.selector),
                executeOnCapturedContext);
        }

        /// <summary>
        /// Waits for four tasks of independent optionals and combines them into one, using a selector on their values.
        /// </summary>
        /// <remarks>
        /// Every task is awaited, even after one returns an exceptional value. If a task faults, the returned task faults
        /// with every input fault in tuple order, so awaiting it throws the first task's fault; otherwise, if a task is
        /// canceled, the returned task is canceled; otherwise the first exceptional value in tuple order wins.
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
                static state => [state.tasks.Item1, state.tasks.Item2, state.tasks.Item3, state.tasks.Item4],
                static state => (state.tasks.Item1.Result, state.tasks.Item2.Result, state.tasks.Item3.Result, state.tasks.Item4.Result).Combine(state.selector),
                executeOnCapturedContext);
        }

        // Waits for `all`, then completes the result: every input fault, else canceled, else combine(state). An async
        // method could only fault with the first input fault, so the result comes from a TaskCompletionSource.
        // Faults and the cancellation token are read from the inputs in tuple order, not from `all`: Task.WhenAll over
        // tasks of different types records them in completion order (.NET 9+), which would make the fault that await
        // throws depend on timing. `inputs` runs only on those paths, so a successful combine allocates no array.
        private static Task<TResult> WhenAll<TState, TResult>(Task all, TState state, Func<TState, Task[]> inputs, Func<TState, TResult> combine, bool executeOnCapturedContext)
        {
            var completion = new TaskCompletionSource<TResult>();
            _ = Complete(all, state, inputs, combine, executeOnCapturedContext, completion);
            return completion.Task;

            [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "TAP: a throwing selector is reported through the returned task.")]
            static async Task Complete(Task all, TState state, Func<TState, Task[]> inputs, Func<TState, TResult> combine, bool executeOnCapturedContext, TaskCompletionSource<TResult> completion)
            {
                var options = ConfigureAwaitOptions.SuppressThrowing;
                if (executeOnCapturedContext) options |= ConfigureAwaitOptions.ContinueOnCapturedContext;
                await all.ConfigureAwait(options);

                if (all.IsFaulted)
                {
                    var faults = new List<Exception>();
                    foreach (var input in inputs(state))
                    {
                        if (input.IsFaulted) faults.AddRange(input.Exception!.InnerExceptions);
                    }

                    completion.SetException(faults);
                    return;
                }

                if (all.IsCanceled)
                {
                    // The first canceled input's token, as awaiting the inputs in order would give.
                    foreach (var input in inputs(state))
                    {
                        if (input.IsCanceled)
                        {
                            completion.SetCanceled(new TaskCanceledException(input).CancellationToken);
                            return;
                        }
                    }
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
