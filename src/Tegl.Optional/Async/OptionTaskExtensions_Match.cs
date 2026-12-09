namespace Tegl.Optional.Async
{
    public static partial class OptionTaskExtensions
    {
        // MatchAsync: the async counterpart of Match. Both handlers are either synchronous or asynchronous; a mix does not
        // compile (wrap the synchronous one: `async () => 0` or `() => Task.FromResult(0)`).

        /// <summary>
        /// Evaluates a specified asynchronous function, based on whether a value is present or not.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TResult">The type of the result.</typeparam>
        /// <param name="option">The optional.</param>
        /// <param name="some">The function to evaluate if the value is present.</param>
        /// <param name="none">The function to evaluate if the value is missing.</param>
        /// <returns>A task producing the result of the evaluated function.</returns>
        public static Task<TResult> MatchAsync<T, TResult>(this Option<T> option, Func<T, Task<TResult>> some, Func<Task<TResult>> none)
        {
            ArgumentNullException.ThrowIfNull(some);
            ArgumentNullException.ThrowIfNull(none);
            if (option.HasValue)
            {
                return TaskGuard.TryInvokeTask(some, option.Value, nameof(some), out var someTask, out var someException)
                    ? someTask
                    : TaskGuard.FromException<TResult>(someException);
            }

            return TaskGuard.TryInvokeTask(none, nameof(none), out var noneTask, out var noneException)
                ? noneTask
                : TaskGuard.FromException<TResult>(noneException);
        }

        /// <summary>
        /// Executes a specified asynchronous action, based on whether a value is present or not.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="option">The optional.</param>
        /// <param name="some">The action to execute if the value is present.</param>
        /// <param name="none">The action to execute if the value is missing.</param>
        /// <returns>A task that completes when the executed action completes.</returns>
        public static Task MatchAsync<T>(this Option<T> option, Func<T, Task> some, Func<Task> none)
        {
            ArgumentNullException.ThrowIfNull(some);
            ArgumentNullException.ThrowIfNull(none);
            if (option.HasValue)
            {
                return TaskGuard.TryInvokeTask(some, option.Value, nameof(some), out var someTask, out var someException)
                    ? someTask
                    : TaskGuard.FromException(someException);
            }

            return TaskGuard.TryInvokeTask(none, nameof(none), out var noneTask, out var noneException)
                ? noneTask
                : TaskGuard.FromException(noneException);
        }

        /// <summary>
        /// Awaits the optional, then evaluates a specified function, based on whether a value is present or not.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TResult">The type of the result.</typeparam>
        /// <param name="optionTask">A task producing the optional.</param>
        /// <param name="some">The function to evaluate if the value is present.</param>
        /// <param name="none">The function to evaluate if the value is missing.</param>
        /// <param name="executeOnCapturedContext">Whether to continue on the captured synchronization context after awaiting <paramref name="optionTask"/>. Defaults to false.</param>
        /// <returns>A task producing the result of the evaluated function.</returns>
        public static Task<TResult> MatchAsync<T, TResult>(this Task<Option<T>> optionTask, Func<T, TResult> some, Func<TResult> none, bool executeOnCapturedContext = false)
        {
            ArgumentNullException.ThrowIfNull(optionTask);
            ArgumentNullException.ThrowIfNull(some);
            ArgumentNullException.ThrowIfNull(none);
            return TaskGuard.TryGetResult(optionTask, out var option)
                ? TaskGuard.Run(static s => s.option.Match(s.some, s.none), (option, some, none))
                : Core(optionTask, some, none, executeOnCapturedContext);

            static async Task<TResult> Core(Task<Option<T>> optionTask, Func<T, TResult> some, Func<TResult> none, bool executeOnCapturedContext)
            {
                var option = await optionTask.ConfigureAwait(executeOnCapturedContext);
                return option.Match(some, none);
            }
        }

        /// <summary>
        /// Awaits the optional, then evaluates a specified asynchronous function, based on whether a value is present or not.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TResult">The type of the result.</typeparam>
        /// <param name="optionTask">A task producing the optional.</param>
        /// <param name="some">The function to evaluate if the value is present.</param>
        /// <param name="none">The function to evaluate if the value is missing.</param>
        /// <param name="executeOnCapturedContext">Whether to continue on the captured synchronization context after awaiting <paramref name="optionTask"/>. Defaults to false.</param>
        /// <returns>A task producing the result of the evaluated function.</returns>
        public static Task<TResult> MatchAsync<T, TResult>(this Task<Option<T>> optionTask, Func<T, Task<TResult>> some, Func<Task<TResult>> none, bool executeOnCapturedContext = false)
        {
            ArgumentNullException.ThrowIfNull(optionTask);
            ArgumentNullException.ThrowIfNull(some);
            ArgumentNullException.ThrowIfNull(none);
            return TaskGuard.TryGetResult(optionTask, out var option) ? option.MatchAsync(some, none) : Core(optionTask, some, none, executeOnCapturedContext);

            static async Task<TResult> Core(Task<Option<T>> optionTask, Func<T, Task<TResult>> some, Func<Task<TResult>> none, bool executeOnCapturedContext)
            {
                var option = await optionTask.ConfigureAwait(executeOnCapturedContext);
                return await option.MatchAsync(some, none).ConfigureAwait(continueOnCapturedContext: false);
            }
        }

        /// <summary>
        /// Awaits the optional, then executes a specified action, based on whether a value is present or not.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="optionTask">A task producing the optional.</param>
        /// <param name="some">The action to execute if the value is present.</param>
        /// <param name="none">The action to execute if the value is missing.</param>
        /// <param name="executeOnCapturedContext">Whether to continue on the captured synchronization context after awaiting <paramref name="optionTask"/>. Defaults to false.</param>
        /// <returns>A task that completes when the executed action has run.</returns>
        public static Task MatchAsync<T>(this Task<Option<T>> optionTask, Action<T> some, Action none, bool executeOnCapturedContext = false)
        {
            ArgumentNullException.ThrowIfNull(optionTask);
            ArgumentNullException.ThrowIfNull(some);
            ArgumentNullException.ThrowIfNull(none);
            return TaskGuard.TryGetResult(optionTask, out var option)
                ? TaskGuard.RunAction(static s => s.option.Match(s.some, s.none), (option, some, none))
                : Core(optionTask, some, none, executeOnCapturedContext);

            static async Task Core(Task<Option<T>> optionTask, Action<T> some, Action none, bool executeOnCapturedContext)
            {
                var option = await optionTask.ConfigureAwait(executeOnCapturedContext);
                option.Match(some, none);
            }
        }

        /// <summary>
        /// Awaits the optional, then executes a specified asynchronous action, based on whether a value is present or not.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="optionTask">A task producing the optional.</param>
        /// <param name="some">The action to execute if the value is present.</param>
        /// <param name="none">The action to execute if the value is missing.</param>
        /// <param name="executeOnCapturedContext">Whether to continue on the captured synchronization context after awaiting <paramref name="optionTask"/>. Defaults to false.</param>
        /// <returns>A task that completes when the executed action completes.</returns>
        public static Task MatchAsync<T>(this Task<Option<T>> optionTask, Func<T, Task> some, Func<Task> none, bool executeOnCapturedContext = false)
        {
            ArgumentNullException.ThrowIfNull(optionTask);
            ArgumentNullException.ThrowIfNull(some);
            ArgumentNullException.ThrowIfNull(none);
            return TaskGuard.TryGetResult(optionTask, out var option) ? option.MatchAsync(some, none) : Core(optionTask, some, none, executeOnCapturedContext);

            static async Task Core(Task<Option<T>> optionTask, Func<T, Task> some, Func<Task> none, bool executeOnCapturedContext)
            {
                var option = await optionTask.ConfigureAwait(executeOnCapturedContext);
                await option.MatchAsync(some, none).ConfigureAwait(continueOnCapturedContext: false);
            }
        }

        /// <summary>
        /// Evaluates a specified asynchronous function, based on whether a value is present or not.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <typeparam name="TResult">The type of the result.</typeparam>
        /// <param name="option">The optional.</param>
        /// <param name="some">The function to evaluate if the value is present.</param>
        /// <param name="none">The function to evaluate if the value is missing, given the exceptional value.</param>
        /// <returns>A task producing the result of the evaluated function.</returns>
        public static Task<TResult> MatchAsync<T, TException, TResult>(this Option<T, TException> option, Func<T, Task<TResult>> some, Func<TException, Task<TResult>> none)
        {
            ArgumentNullException.ThrowIfNull(some);
            ArgumentNullException.ThrowIfNull(none);
            if (option.HasValue)
            {
                return TaskGuard.TryInvokeTask(some, option.Value, nameof(some), out var someTask, out var someException)
                    ? someTask
                    : TaskGuard.FromException<TResult>(someException);
            }

            return TaskGuard.TryInvokeTask(none, option.Exception, nameof(none), out var noneTask, out var noneException)
                ? noneTask
                : TaskGuard.FromException<TResult>(noneException);
        }

        /// <summary>
        /// Executes a specified asynchronous action, based on whether a value is present or not.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <param name="option">The optional.</param>
        /// <param name="some">The action to execute if the value is present.</param>
        /// <param name="none">The action to execute if the value is missing, given the exceptional value.</param>
        /// <returns>A task that completes when the executed action completes.</returns>
        public static Task MatchAsync<T, TException>(this Option<T, TException> option, Func<T, Task> some, Func<TException, Task> none)
        {
            ArgumentNullException.ThrowIfNull(some);
            ArgumentNullException.ThrowIfNull(none);
            if (option.HasValue)
            {
                return TaskGuard.TryInvokeTask(some, option.Value, nameof(some), out var someTask, out var someException)
                    ? someTask
                    : TaskGuard.FromException(someException);
            }

            return TaskGuard.TryInvokeTask(none, option.Exception, nameof(none), out var noneTask, out var noneException)
                ? noneTask
                : TaskGuard.FromException(noneException);
        }

        /// <summary>
        /// Awaits the optional, then evaluates a specified function, based on whether a value is present or not.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <typeparam name="TResult">The type of the result.</typeparam>
        /// <param name="optionTask">A task producing the optional.</param>
        /// <param name="some">The function to evaluate if the value is present.</param>
        /// <param name="none">The function to evaluate if the value is missing, given the exceptional value.</param>
        /// <param name="executeOnCapturedContext">Whether to continue on the captured synchronization context after awaiting <paramref name="optionTask"/>. Defaults to false.</param>
        /// <returns>A task producing the result of the evaluated function.</returns>
        public static Task<TResult> MatchAsync<T, TException, TResult>(this Task<Option<T, TException>> optionTask, Func<T, TResult> some, Func<TException, TResult> none, bool executeOnCapturedContext = false)
        {
            ArgumentNullException.ThrowIfNull(optionTask);
            ArgumentNullException.ThrowIfNull(some);
            ArgumentNullException.ThrowIfNull(none);
            return TaskGuard.TryGetResult(optionTask, out var option)
                ? TaskGuard.Run(static s => s.option.Match(s.some, s.none), (option, some, none))
                : Core(optionTask, some, none, executeOnCapturedContext);

            static async Task<TResult> Core(Task<Option<T, TException>> optionTask, Func<T, TResult> some, Func<TException, TResult> none, bool executeOnCapturedContext)
            {
                var option = await optionTask.ConfigureAwait(executeOnCapturedContext);
                return option.Match(some, none);
            }
        }

        /// <summary>
        /// Awaits the optional, then evaluates a specified asynchronous function, based on whether a value is present or not.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <typeparam name="TResult">The type of the result.</typeparam>
        /// <param name="optionTask">A task producing the optional.</param>
        /// <param name="some">The function to evaluate if the value is present.</param>
        /// <param name="none">The function to evaluate if the value is missing, given the exceptional value.</param>
        /// <param name="executeOnCapturedContext">Whether to continue on the captured synchronization context after awaiting <paramref name="optionTask"/>. Defaults to false.</param>
        /// <returns>A task producing the result of the evaluated function.</returns>
        public static Task<TResult> MatchAsync<T, TException, TResult>(this Task<Option<T, TException>> optionTask, Func<T, Task<TResult>> some, Func<TException, Task<TResult>> none, bool executeOnCapturedContext = false)
        {
            ArgumentNullException.ThrowIfNull(optionTask);
            ArgumentNullException.ThrowIfNull(some);
            ArgumentNullException.ThrowIfNull(none);
            return TaskGuard.TryGetResult(optionTask, out var option) ? option.MatchAsync(some, none) : Core(optionTask, some, none, executeOnCapturedContext);

            static async Task<TResult> Core(Task<Option<T, TException>> optionTask, Func<T, Task<TResult>> some, Func<TException, Task<TResult>> none, bool executeOnCapturedContext)
            {
                var option = await optionTask.ConfigureAwait(executeOnCapturedContext);
                return await option.MatchAsync(some, none).ConfigureAwait(continueOnCapturedContext: false);
            }
        }

        /// <summary>
        /// Awaits the optional, then executes a specified action, based on whether a value is present or not.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <param name="optionTask">A task producing the optional.</param>
        /// <param name="some">The action to execute if the value is present.</param>
        /// <param name="none">The action to execute if the value is missing, given the exceptional value.</param>
        /// <param name="executeOnCapturedContext">Whether to continue on the captured synchronization context after awaiting <paramref name="optionTask"/>. Defaults to false.</param>
        /// <returns>A task that completes when the executed action has run.</returns>
        public static Task MatchAsync<T, TException>(this Task<Option<T, TException>> optionTask, Action<T> some, Action<TException> none, bool executeOnCapturedContext = false)
        {
            ArgumentNullException.ThrowIfNull(optionTask);
            ArgumentNullException.ThrowIfNull(some);
            ArgumentNullException.ThrowIfNull(none);
            return TaskGuard.TryGetResult(optionTask, out var option)
                ? TaskGuard.RunAction(static s => s.option.Match(s.some, s.none), (option, some, none))
                : Core(optionTask, some, none, executeOnCapturedContext);

            static async Task Core(Task<Option<T, TException>> optionTask, Action<T> some, Action<TException> none, bool executeOnCapturedContext)
            {
                var option = await optionTask.ConfigureAwait(executeOnCapturedContext);
                option.Match(some, none);
            }
        }

        /// <summary>
        /// Awaits the optional, then executes a specified asynchronous action, based on whether a value is present or not.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <param name="optionTask">A task producing the optional.</param>
        /// <param name="some">The action to execute if the value is present.</param>
        /// <param name="none">The action to execute if the value is missing, given the exceptional value.</param>
        /// <param name="executeOnCapturedContext">Whether to continue on the captured synchronization context after awaiting <paramref name="optionTask"/>. Defaults to false.</param>
        /// <returns>A task that completes when the executed action completes.</returns>
        public static Task MatchAsync<T, TException>(this Task<Option<T, TException>> optionTask, Func<T, Task> some, Func<TException, Task> none, bool executeOnCapturedContext = false)
        {
            ArgumentNullException.ThrowIfNull(optionTask);
            ArgumentNullException.ThrowIfNull(some);
            ArgumentNullException.ThrowIfNull(none);
            return TaskGuard.TryGetResult(optionTask, out var option) ? option.MatchAsync(some, none) : Core(optionTask, some, none, executeOnCapturedContext);

            static async Task Core(Task<Option<T, TException>> optionTask, Func<T, Task> some, Func<TException, Task> none, bool executeOnCapturedContext)
            {
                var option = await optionTask.ConfigureAwait(executeOnCapturedContext);
                await option.MatchAsync(some, none).ConfigureAwait(continueOnCapturedContext: false);
            }
        }
    }
}
