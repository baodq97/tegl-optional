namespace Tegl.Optional.Async
{
    public static partial class OptionTaskExtensions
    {
        // TapAsync / TapNoneAsync / TapExceptionAsync: side effects that return the option unchanged. The synchronous
        // Tap on an option has an [Obsolete(error: true)] overload for Task-returning actions, so an async lambda passed to
        // Tap is a compile error instead of a dropped task. On a task, both kinds of action share the TapAsync name.
        // Fast paths as elsewhere: an option whose side does not match returns a completed task without calling the action
        // (the cached None task for an empty Option<T>, a new task otherwise); a completed receiver runs the action
        // synchronously and returns the receiver task itself; a completed action task needs no state machine.

        /// <summary>
        /// Executes a specified asynchronous action on the value, if present, and returns the optional unchanged.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="option">The optional.</param>
        /// <param name="some">The action to execute if the value is present.</param>
        /// <returns>A task producing the optional, once the action has completed.</returns>
        public static Task<Option<T>> TapAsync<T>(this Option<T> option, Func<T, Task> some)
        {
            ArgumentNullException.ThrowIfNull(some);
            if (!option.HasValue) return CompletedTask<T>.None;
            return Effect(some, option.Value, nameof(some), option, receiver: null);
        }

        /// <summary>
        /// Executes a specified asynchronous action if no value is present, and returns the optional unchanged.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="option">The optional.</param>
        /// <param name="none">The action to execute if the value is missing.</param>
        /// <returns>A task producing the optional, once the action has completed.</returns>
        public static Task<Option<T>> TapNoneAsync<T>(this Option<T> option, Func<Task> none)
        {
            ArgumentNullException.ThrowIfNull(none);
            if (option.HasValue) return Task.FromResult(option);
            return TaskGuard.TryInvokeTask(none, nameof(none), out var effectTask, out var exception)
                ? Continue(effectTask, option, CompletedTask<T>.None)
                : TaskGuard.FromException<Option<T>>(exception);
        }

        /// <summary>
        /// Awaits the optional, then executes a specified action on the value, if present, and returns the optional unchanged.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="optionTask">A task producing the optional.</param>
        /// <param name="some">The action to execute if the value is present.</param>
        /// <param name="executeOnCapturedContext">Whether to continue on the captured synchronization context after awaiting <paramref name="optionTask"/>. Defaults to false.</param>
        /// <returns>A task producing the optional, once the action has run.</returns>
        public static Task<Option<T>> TapAsync<T>(this Task<Option<T>> optionTask, Action<T> some, bool executeOnCapturedContext = false)
        {
            ArgumentNullException.ThrowIfNull(optionTask);
            ArgumentNullException.ThrowIfNull(some);
            if (!TaskGuard.TryGetResult(optionTask, out var option)) return Core(optionTask, some, executeOnCapturedContext);
            if (!option.HasValue) return optionTask;
            return Effect(some, option.Value, optionTask);

            static async Task<Option<T>> Core(Task<Option<T>> optionTask, Action<T> some, bool executeOnCapturedContext)
            {
                var option = await optionTask.ConfigureAwait(executeOnCapturedContext);
                return option.Tap(some);
            }
        }

        /// <summary>
        /// Awaits the optional, then executes a specified asynchronous action on the value, if present, and returns the optional unchanged.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="optionTask">A task producing the optional.</param>
        /// <param name="some">The action to execute if the value is present.</param>
        /// <param name="executeOnCapturedContext">Whether to continue on the captured synchronization context after awaiting <paramref name="optionTask"/>. Defaults to false.</param>
        /// <returns>A task producing the optional, once the action has completed.</returns>
        public static Task<Option<T>> TapAsync<T>(this Task<Option<T>> optionTask, Func<T, Task> some, bool executeOnCapturedContext = false)
        {
            ArgumentNullException.ThrowIfNull(optionTask);
            ArgumentNullException.ThrowIfNull(some);
            if (!TaskGuard.TryGetResult(optionTask, out var option)) return Core(optionTask, some, executeOnCapturedContext);
            if (!option.HasValue) return optionTask;
            return Effect(some, option.Value, nameof(some), option, optionTask);

            static async Task<Option<T>> Core(Task<Option<T>> optionTask, Func<T, Task> some, bool executeOnCapturedContext)
            {
                var option = await optionTask.ConfigureAwait(executeOnCapturedContext);
                return await option.TapAsync(some).ConfigureAwait(continueOnCapturedContext: false);
            }
        }

        /// <summary>
        /// Awaits the optional, then executes a specified action if no value is present, and returns the optional unchanged.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="optionTask">A task producing the optional.</param>
        /// <param name="none">The action to execute if the value is missing.</param>
        /// <param name="executeOnCapturedContext">Whether to continue on the captured synchronization context after awaiting <paramref name="optionTask"/>. Defaults to false.</param>
        /// <returns>A task producing the optional, once the action has run.</returns>
        public static Task<Option<T>> TapNoneAsync<T>(this Task<Option<T>> optionTask, Action none, bool executeOnCapturedContext = false)
        {
            ArgumentNullException.ThrowIfNull(optionTask);
            ArgumentNullException.ThrowIfNull(none);
            if (!TaskGuard.TryGetResult(optionTask, out var option)) return Core(optionTask, none, executeOnCapturedContext);
            if (option.HasValue) return optionTask;
            return TaskGuard.TryInvoke(none, out var exception) ? optionTask : TaskGuard.FromException<Option<T>>(exception);

            static async Task<Option<T>> Core(Task<Option<T>> optionTask, Action none, bool executeOnCapturedContext)
            {
                var option = await optionTask.ConfigureAwait(executeOnCapturedContext);
                return option.TapNone(none);
            }
        }

        /// <summary>
        /// Awaits the optional, then executes a specified asynchronous action if no value is present, and returns the optional unchanged.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="optionTask">A task producing the optional.</param>
        /// <param name="none">The action to execute if the value is missing.</param>
        /// <param name="executeOnCapturedContext">Whether to continue on the captured synchronization context after awaiting <paramref name="optionTask"/>. Defaults to false.</param>
        /// <returns>A task producing the optional, once the action has completed.</returns>
        public static Task<Option<T>> TapNoneAsync<T>(this Task<Option<T>> optionTask, Func<Task> none, bool executeOnCapturedContext = false)
        {
            ArgumentNullException.ThrowIfNull(optionTask);
            ArgumentNullException.ThrowIfNull(none);
            if (!TaskGuard.TryGetResult(optionTask, out var option)) return Core(optionTask, none, executeOnCapturedContext);
            if (option.HasValue) return optionTask;
            return TaskGuard.TryInvokeTask(none, nameof(none), out var effectTask, out var exception)
                ? Continue(effectTask, option, optionTask)
                : TaskGuard.FromException<Option<T>>(exception);

            static async Task<Option<T>> Core(Task<Option<T>> optionTask, Func<Task> none, bool executeOnCapturedContext)
            {
                var option = await optionTask.ConfigureAwait(executeOnCapturedContext);
                return await option.TapNoneAsync(none).ConfigureAwait(continueOnCapturedContext: false);
            }
        }

        /// <summary>
        /// Executes a specified asynchronous action on the value, if present, and returns the optional unchanged.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <param name="option">The optional.</param>
        /// <param name="some">The action to execute if the value is present.</param>
        /// <returns>A task producing the optional, once the action has completed.</returns>
        public static Task<Option<T, TException>> TapAsync<T, TException>(this Option<T, TException> option, Func<T, Task> some)
        {
            ArgumentNullException.ThrowIfNull(some);
            if (!option.HasValue) return Task.FromResult(option);
            return Effect(some, option.Value, nameof(some), option, receiver: null);
        }

        /// <summary>
        /// Executes a specified asynchronous action on the exceptional value, if no value is present, and returns the optional unchanged.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <param name="option">The optional.</param>
        /// <param name="none">The action to execute if the value is missing, given the exceptional value.</param>
        /// <returns>A task producing the optional, once the action has completed.</returns>
        public static Task<Option<T, TException>> TapExceptionAsync<T, TException>(this Option<T, TException> option, Func<TException, Task> none)
        {
            ArgumentNullException.ThrowIfNull(none);
            if (option.HasValue) return Task.FromResult(option);
            return Effect(none, option.Exception, nameof(none), option, receiver: null);
        }

        /// <summary>
        /// Awaits the optional, then executes a specified action on the value, if present, and returns the optional unchanged.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <param name="optionTask">A task producing the optional.</param>
        /// <param name="some">The action to execute if the value is present.</param>
        /// <param name="executeOnCapturedContext">Whether to continue on the captured synchronization context after awaiting <paramref name="optionTask"/>. Defaults to false.</param>
        /// <returns>A task producing the optional, once the action has run.</returns>
        public static Task<Option<T, TException>> TapAsync<T, TException>(this Task<Option<T, TException>> optionTask, Action<T> some, bool executeOnCapturedContext = false)
        {
            ArgumentNullException.ThrowIfNull(optionTask);
            ArgumentNullException.ThrowIfNull(some);
            if (!TaskGuard.TryGetResult(optionTask, out var option)) return Core(optionTask, some, executeOnCapturedContext);
            if (!option.HasValue) return optionTask;
            return Effect(some, option.Value, optionTask);

            static async Task<Option<T, TException>> Core(Task<Option<T, TException>> optionTask, Action<T> some, bool executeOnCapturedContext)
            {
                var option = await optionTask.ConfigureAwait(executeOnCapturedContext);
                return option.Tap(some);
            }
        }

        /// <summary>
        /// Awaits the optional, then executes a specified asynchronous action on the value, if present, and returns the optional unchanged.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <param name="optionTask">A task producing the optional.</param>
        /// <param name="some">The action to execute if the value is present.</param>
        /// <param name="executeOnCapturedContext">Whether to continue on the captured synchronization context after awaiting <paramref name="optionTask"/>. Defaults to false.</param>
        /// <returns>A task producing the optional, once the action has completed.</returns>
        public static Task<Option<T, TException>> TapAsync<T, TException>(this Task<Option<T, TException>> optionTask, Func<T, Task> some, bool executeOnCapturedContext = false)
        {
            ArgumentNullException.ThrowIfNull(optionTask);
            ArgumentNullException.ThrowIfNull(some);
            if (!TaskGuard.TryGetResult(optionTask, out var option)) return Core(optionTask, some, executeOnCapturedContext);
            if (!option.HasValue) return optionTask;
            return Effect(some, option.Value, nameof(some), option, optionTask);

            static async Task<Option<T, TException>> Core(Task<Option<T, TException>> optionTask, Func<T, Task> some, bool executeOnCapturedContext)
            {
                var option = await optionTask.ConfigureAwait(executeOnCapturedContext);
                return await option.TapAsync(some).ConfigureAwait(continueOnCapturedContext: false);
            }
        }

        /// <summary>
        /// Awaits the optional, then executes a specified action on the exceptional value, if no value is present, and returns the optional unchanged.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <param name="optionTask">A task producing the optional.</param>
        /// <param name="none">The action to execute if the value is missing, given the exceptional value.</param>
        /// <param name="executeOnCapturedContext">Whether to continue on the captured synchronization context after awaiting <paramref name="optionTask"/>. Defaults to false.</param>
        /// <returns>A task producing the optional, once the action has run.</returns>
        public static Task<Option<T, TException>> TapExceptionAsync<T, TException>(this Task<Option<T, TException>> optionTask, Action<TException> none, bool executeOnCapturedContext = false)
        {
            ArgumentNullException.ThrowIfNull(optionTask);
            ArgumentNullException.ThrowIfNull(none);
            if (!TaskGuard.TryGetResult(optionTask, out var option)) return Core(optionTask, none, executeOnCapturedContext);
            if (option.HasValue) return optionTask;
            return Effect(none, option.Exception, optionTask);

            static async Task<Option<T, TException>> Core(Task<Option<T, TException>> optionTask, Action<TException> none, bool executeOnCapturedContext)
            {
                var option = await optionTask.ConfigureAwait(executeOnCapturedContext);
                return option.TapException(none);
            }
        }

        /// <summary>
        /// Awaits the optional, then executes a specified asynchronous action on the exceptional value, if no value is present, and returns the optional unchanged.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <param name="optionTask">A task producing the optional.</param>
        /// <param name="none">The action to execute if the value is missing, given the exceptional value.</param>
        /// <param name="executeOnCapturedContext">Whether to continue on the captured synchronization context after awaiting <paramref name="optionTask"/>. Defaults to false.</param>
        /// <returns>A task producing the optional, once the action has completed.</returns>
        public static Task<Option<T, TException>> TapExceptionAsync<T, TException>(this Task<Option<T, TException>> optionTask, Func<TException, Task> none, bool executeOnCapturedContext = false)
        {
            ArgumentNullException.ThrowIfNull(optionTask);
            ArgumentNullException.ThrowIfNull(none);
            if (!TaskGuard.TryGetResult(optionTask, out var option)) return Core(optionTask, none, executeOnCapturedContext);
            if (option.HasValue) return optionTask;
            return Effect(none, option.Exception, nameof(none), option, optionTask);

            static async Task<Option<T, TException>> Core(Task<Option<T, TException>> optionTask, Func<TException, Task> none, bool executeOnCapturedContext)
            {
                var option = await optionTask.ConfigureAwait(executeOnCapturedContext);
                return await option.TapExceptionAsync(none).ConfigureAwait(continueOnCapturedContext: false);
            }
        }

        // Runs a synchronous action on a completed receiver: the receiver itself on success, a faulted task otherwise.
        private static Task<TOption> Effect<TArg, TOption>(Action<TArg> action, TArg arg, Task<TOption> receiver) =>
            TaskGuard.TryInvoke(action, arg, out var exception) ? receiver : TaskGuard.FromException<TOption>(exception);

        // Starts an asynchronous action, then continues with the option (see Continue).
        private static Task<TOption> Effect<TArg, TOption>(Func<TArg, Task> action, TArg arg, string actionName, TOption option, Task<TOption>? receiver) =>
            TaskGuard.TryInvokeTask(action, arg, actionName, out var effectTask, out var exception)
                ? Continue(effectTask, option, receiver)
                : TaskGuard.FromException<TOption>(exception);

        // The option once the action's task has completed. A completed action returns at once: the receiver task (or a
        // cached task) when there is one, so the fast path allocates nothing.
        private static Task<TOption> Continue<TOption>(Task effectTask, TOption option, Task<TOption>? receiver)
        {
            return effectTask.IsCompletedSuccessfully ? receiver ?? Task.FromResult(option) : Core(effectTask, option);

            static async Task<TOption> Core(Task effectTask, TOption option)
            {
                await effectTask.ConfigureAwait(continueOnCapturedContext: false);
                return option;
            }
        }
    }
}
