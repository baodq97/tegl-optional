namespace Tegl.Optional.Async
{
    /// <summary>
    /// Asynchronous combinators for <see cref="Option{T}"/> and <see cref="Option{T, TException}"/>, on optionals and on tasks producing optionals.
    /// </summary>
    /// <remarks>
    /// Errors follow the Task-based Asynchronous Pattern. A null argument throws <see cref="ArgumentNullException"/> from the call itself.
    /// Every other error is reported through the returned task, even when the method completes synchronously: an exception thrown by a delegate
    /// (an <see cref="OperationCanceledException"/> cancels the task), a delegate returning a null task (<see cref="InvalidOperationException"/>),
    /// and a faulted or canceled receiver task. Exceptions are never turned into exceptional values of <see cref="Option{T, TException}"/>.
    /// </remarks>
    [SuppressMessage("ApiDesign", "RS0026:Do not add multiple public overloads with optional parameters", Justification = "Upstream design: every Task-receiver overload ends with the same optional `bool executeOnCapturedContext = false`, so overloads differ only in their required parameters.")]
    [SuppressMessage("ApiDesign", "RS0027:API with optional parameter(s) should have the most parameters amongst its public overloads", Justification = "See RS0026: the optional parameter is the same trailing flag on every Task-receiver overload.")]
    public static partial class OptionTaskExtensions
    {
        // Each method validates its arguments synchronously (usage errors throw), then:
        // - completes synchronously when it can: a None option, a receiver task that already completed successfully, or a
        //   delegate task that already completed. Delegates run through TaskGuard, so their failures still end up in the
        //   returned task. A None result comes from a cached task, and an unchanged option reuses the receiver task.
        // - otherwise returns a static local async `Core`, which awaits with ConfigureAwait.

        /// <summary>
        /// Transforms the value, if present, using an asynchronous function.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TResult">The type of the resulting value.</typeparam>
        /// <param name="option">The optional.</param>
        /// <param name="mapping">The function used to transform the value.</param>
        /// <returns>A task producing the resulting optional.</returns>
        public static Task<Option<TResult>> MapAsync<T, TResult>(this Option<T> option, Func<T, Task<TResult>> mapping)
        {
            ArgumentNullException.ThrowIfNull(mapping);
            if (!option.HasValue) return CompletedTask<TResult>.None;
            if (!TaskGuard.TryInvokeTask(mapping, option.Value, nameof(mapping), out var resultTask, out var exception)) return TaskGuard.FromException<Option<TResult>>(exception);
            return TaskGuard.TryGetResult(resultTask, out var result) ? Task.FromResult(result.Some()) : Core(resultTask);

            static async Task<Option<TResult>> Core(Task<TResult> resultTask)
            {
                var result = await resultTask.ConfigureAwait(continueOnCapturedContext: false);
                return result.Some();
            }
        }

        /// <summary>
        /// Awaits the optional, then transforms the value, if present, using a function.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TResult">The type of the resulting value.</typeparam>
        /// <param name="optionTask">A task producing the optional.</param>
        /// <param name="mapping">The function used to transform the value.</param>
        /// <param name="executeOnCapturedContext">Whether to continue on the captured synchronization context after awaiting <paramref name="optionTask"/>. Defaults to false.</param>
        /// <returns>A task producing the resulting optional.</returns>
        public static Task<Option<TResult>> MapAsync<T, TResult>(this Task<Option<T>> optionTask, Func<T, TResult> mapping, bool executeOnCapturedContext = false)
        {
            ArgumentNullException.ThrowIfNull(optionTask);
            ArgumentNullException.ThrowIfNull(mapping);
            return TaskGuard.TryGetResult(optionTask, out var option)
                ? TaskGuard.RunMaybe(static s => s.option.Map(s.mapping), (option, mapping))
                : Core(optionTask, mapping, executeOnCapturedContext);

            static async Task<Option<TResult>> Core(Task<Option<T>> optionTask, Func<T, TResult> mapping, bool executeOnCapturedContext)
            {
                var option = await optionTask.ConfigureAwait(executeOnCapturedContext);
                return option.Map(mapping);
            }
        }

        /// <summary>
        /// Awaits the optional, then transforms the value, if present, using an asynchronous function.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TResult">The type of the resulting value.</typeparam>
        /// <param name="optionTask">A task producing the optional.</param>
        /// <param name="mapping">The function used to transform the value.</param>
        /// <param name="executeOnCapturedContext">Whether to continue on the captured synchronization context after awaiting <paramref name="optionTask"/>. Defaults to false.</param>
        /// <returns>A task producing the resulting optional.</returns>
        public static Task<Option<TResult>> MapAsync<T, TResult>(this Task<Option<T>> optionTask, Func<T, Task<TResult>> mapping, bool executeOnCapturedContext = false)
        {
            ArgumentNullException.ThrowIfNull(optionTask);
            ArgumentNullException.ThrowIfNull(mapping);
            return TaskGuard.TryGetResult(optionTask, out var option) ? option.MapAsync(mapping) : Core(optionTask, mapping, executeOnCapturedContext);

            static async Task<Option<TResult>> Core(Task<Option<T>> optionTask, Func<T, Task<TResult>> mapping, bool executeOnCapturedContext)
            {
                var option = await optionTask.ConfigureAwait(executeOnCapturedContext);
                return await option.MapAsync(mapping).ConfigureAwait(continueOnCapturedContext: false);
            }
        }

        /// <summary>
        /// Transforms the value, if present, into another optional using an asynchronous function.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TResult">The type of the resulting value.</typeparam>
        /// <param name="option">The optional.</param>
        /// <param name="mapping">The function used to transform the value.</param>
        /// <returns>A task producing the resulting optional.</returns>
        public static Task<Option<TResult>> FlatMapAsync<T, TResult>(this Option<T> option, Func<T, Task<Option<TResult>>> mapping)
        {
            ArgumentNullException.ThrowIfNull(mapping);
            if (!option.HasValue) return CompletedTask<TResult>.None;
            return TaskGuard.TryInvokeTask(mapping, option.Value, nameof(mapping), out var resultOptionTask, out var exception)
                ? resultOptionTask
                : TaskGuard.FromException<Option<TResult>>(exception);
        }

        /// <summary>
        /// Awaits the optional, then transforms the value, if present, into another optional using a function.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TResult">The type of the resulting value.</typeparam>
        /// <param name="optionTask">A task producing the optional.</param>
        /// <param name="mapping">The function used to transform the value.</param>
        /// <param name="executeOnCapturedContext">Whether to continue on the captured synchronization context after awaiting <paramref name="optionTask"/>. Defaults to false.</param>
        /// <returns>A task producing the resulting optional.</returns>
        public static Task<Option<TResult>> FlatMapAsync<T, TResult>(this Task<Option<T>> optionTask, Func<T, Option<TResult>> mapping, bool executeOnCapturedContext = false)
        {
            ArgumentNullException.ThrowIfNull(optionTask);
            ArgumentNullException.ThrowIfNull(mapping);
            return TaskGuard.TryGetResult(optionTask, out var option)
                ? TaskGuard.RunMaybe(static s => s.option.FlatMap(s.mapping), (option, mapping))
                : Core(optionTask, mapping, executeOnCapturedContext);

            static async Task<Option<TResult>> Core(Task<Option<T>> optionTask, Func<T, Option<TResult>> mapping, bool executeOnCapturedContext)
            {
                var option = await optionTask.ConfigureAwait(executeOnCapturedContext);
                return option.FlatMap(mapping);
            }
        }

        /// <summary>
        /// Awaits the optional, then transforms the value, if present, into another optional using an asynchronous function.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TResult">The type of the resulting value.</typeparam>
        /// <param name="optionTask">A task producing the optional.</param>
        /// <param name="mapping">The function used to transform the value.</param>
        /// <param name="executeOnCapturedContext">Whether to continue on the captured synchronization context after awaiting <paramref name="optionTask"/>. Defaults to false.</param>
        /// <returns>A task producing the resulting optional.</returns>
        public static Task<Option<TResult>> FlatMapAsync<T, TResult>(this Task<Option<T>> optionTask, Func<T, Task<Option<TResult>>> mapping, bool executeOnCapturedContext = false)
        {
            ArgumentNullException.ThrowIfNull(optionTask);
            ArgumentNullException.ThrowIfNull(mapping);
            return TaskGuard.TryGetResult(optionTask, out var option) ? option.FlatMapAsync(mapping) : Core(optionTask, mapping, executeOnCapturedContext);

            static async Task<Option<TResult>> Core(Task<Option<T>> optionTask, Func<T, Task<Option<TResult>>> mapping, bool executeOnCapturedContext)
            {
                var option = await optionTask.ConfigureAwait(executeOnCapturedContext);
                return await option.FlatMapAsync(mapping).ConfigureAwait(continueOnCapturedContext: false);
            }
        }

        /// <summary>
        /// Transforms the value, if present, into another optional using an asynchronous function.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TResult">The type of the resulting value.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <param name="option">The optional.</param>
        /// <param name="mapping">The function used to transform the value.</param>
        /// <returns>A task producing the resulting optional.</returns>
        public static Task<Option<TResult>> FlatMapAsync<T, TResult, TException>(this Option<T> option, Func<T, Task<Option<TResult, TException>>> mapping)
        {
            ArgumentNullException.ThrowIfNull(mapping);
            if (!option.HasValue) return CompletedTask<TResult>.None;
            if (!TaskGuard.TryInvokeTask(mapping, option.Value, nameof(mapping), out var resultOptionTask, out var exception)) return TaskGuard.FromException<Option<TResult>>(exception);
            return TaskGuard.TryGetResult(resultOptionTask, out var resultOption) ? CompletedTask.From(resultOption.WithoutException()) : Core(resultOptionTask);

            static async Task<Option<TResult>> Core(Task<Option<TResult, TException>> resultOptionTask)
            {
                var resultOption = await resultOptionTask.ConfigureAwait(continueOnCapturedContext: false);
                return resultOption.WithoutException();
            }
        }

        /// <summary>
        /// Awaits the optional, then transforms the value, if present, into another optional using a function.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TResult">The type of the resulting value.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <param name="optionTask">A task producing the optional.</param>
        /// <param name="mapping">The function used to transform the value.</param>
        /// <param name="executeOnCapturedContext">Whether to continue on the captured synchronization context after awaiting <paramref name="optionTask"/>. Defaults to false.</param>
        /// <returns>A task producing the resulting optional.</returns>
        public static Task<Option<TResult>> FlatMapAsync<T, TResult, TException>(this Task<Option<T>> optionTask, Func<T, Option<TResult, TException>> mapping, bool executeOnCapturedContext = false)
        {
            ArgumentNullException.ThrowIfNull(optionTask);
            ArgumentNullException.ThrowIfNull(mapping);
            return TaskGuard.TryGetResult(optionTask, out var option)
                ? TaskGuard.RunMaybe(static s => s.option.FlatMap(s.mapping), (option, mapping))
                : Core(optionTask, mapping, executeOnCapturedContext);

            static async Task<Option<TResult>> Core(Task<Option<T>> optionTask, Func<T, Option<TResult, TException>> mapping, bool executeOnCapturedContext)
            {
                var option = await optionTask.ConfigureAwait(executeOnCapturedContext);
                return option.FlatMap(mapping);
            }
        }

        /// <summary>
        /// Awaits the optional, then transforms the value, if present, into another optional using an asynchronous function.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TResult">The type of the resulting value.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <param name="optionTask">A task producing the optional.</param>
        /// <param name="mapping">The function used to transform the value.</param>
        /// <param name="executeOnCapturedContext">Whether to continue on the captured synchronization context after awaiting <paramref name="optionTask"/>. Defaults to false.</param>
        /// <returns>A task producing the resulting optional.</returns>
        public static Task<Option<TResult>> FlatMapAsync<T, TResult, TException>(this Task<Option<T>> optionTask, Func<T, Task<Option<TResult, TException>>> mapping, bool executeOnCapturedContext = false)
        {
            ArgumentNullException.ThrowIfNull(optionTask);
            ArgumentNullException.ThrowIfNull(mapping);
            return TaskGuard.TryGetResult(optionTask, out var option) ? option.FlatMapAsync(mapping) : Core(optionTask, mapping, executeOnCapturedContext);

            static async Task<Option<TResult>> Core(Task<Option<T>> optionTask, Func<T, Task<Option<TResult, TException>>> mapping, bool executeOnCapturedContext)
            {
                var option = await optionTask.ConfigureAwait(executeOnCapturedContext);
                return await option.FlatMapAsync(mapping).ConfigureAwait(continueOnCapturedContext: false);
            }
        }

        /// <summary>
        /// Empties the optional if the value is present but does not satisfy an asynchronous predicate.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="option">The optional.</param>
        /// <param name="predicate">The predicate the value must satisfy.</param>
        /// <returns>A task producing the resulting optional.</returns>
        public static Task<Option<T>> FilterAsync<T>(this Option<T> option, Func<T, Task<bool>> predicate)
        {
            ArgumentNullException.ThrowIfNull(predicate);
            if (!option.HasValue) return CompletedTask<T>.None;
            if (!TaskGuard.TryInvokeTask(predicate, option.Value, nameof(predicate), out var predicateTask, out var exception)) return TaskGuard.FromException<Option<T>>(exception);
            if (!TaskGuard.TryGetResult(predicateTask, out var condition)) return Core(option, predicateTask);
            return condition ? Task.FromResult(option) : CompletedTask<T>.None;

            static async Task<Option<T>> Core(Option<T> option, Task<bool> predicateTask)
            {
                var condition = await predicateTask.ConfigureAwait(continueOnCapturedContext: false);
                return option.Filter(condition);
            }
        }

        /// <summary>
        /// Awaits the optional, then empties the optional if the value is present but does not satisfy a predicate.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="optionTask">A task producing the optional.</param>
        /// <param name="predicate">The predicate the value must satisfy.</param>
        /// <param name="executeOnCapturedContext">Whether to continue on the captured synchronization context after awaiting <paramref name="optionTask"/>. Defaults to false.</param>
        /// <returns>A task producing the resulting optional.</returns>
        public static Task<Option<T>> FilterAsync<T>(this Task<Option<T>> optionTask, Func<T, bool> predicate, bool executeOnCapturedContext = false)
        {
            ArgumentNullException.ThrowIfNull(optionTask);
            ArgumentNullException.ThrowIfNull(predicate);
            if (!TaskGuard.TryGetResult(optionTask, out var option)) return Core(optionTask, predicate, executeOnCapturedContext);
            if (!option.HasValue) return optionTask;
            if (!TaskGuard.TryInvoke(predicate, option.Value, out var condition, out var exception)) return TaskGuard.FromException<Option<T>>(exception);
            return condition ? optionTask : CompletedTask<T>.None;

            static async Task<Option<T>> Core(Task<Option<T>> optionTask, Func<T, bool> predicate, bool executeOnCapturedContext)
            {
                var option = await optionTask.ConfigureAwait(executeOnCapturedContext);
                return option.Filter(predicate);
            }
        }

        /// <summary>
        /// Awaits the optional, then empties the optional if the value is present but does not satisfy an asynchronous predicate.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="optionTask">A task producing the optional.</param>
        /// <param name="predicate">The predicate the value must satisfy.</param>
        /// <param name="executeOnCapturedContext">Whether to continue on the captured synchronization context after awaiting <paramref name="optionTask"/>. Defaults to false.</param>
        /// <returns>A task producing the resulting optional.</returns>
        public static Task<Option<T>> FilterAsync<T>(this Task<Option<T>> optionTask, Func<T, Task<bool>> predicate, bool executeOnCapturedContext = false)
        {
            ArgumentNullException.ThrowIfNull(optionTask);
            ArgumentNullException.ThrowIfNull(predicate);
            return TaskGuard.TryGetResult(optionTask, out var option) ? option.FilterAsync(predicate) : Core(optionTask, predicate, executeOnCapturedContext);

            static async Task<Option<T>> Core(Task<Option<T>> optionTask, Func<T, Task<bool>> predicate, bool executeOnCapturedContext)
            {
                var option = await optionTask.ConfigureAwait(executeOnCapturedContext);
                return await option.FilterAsync(predicate).ConfigureAwait(continueOnCapturedContext: false);
            }
        }

        /// <summary>
        /// Awaits the optional, then empties the optional if its value is null.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="optionTask">A task producing the optional.</param>
        /// <returns>A task producing the resulting optional.</returns>
        public static Task<Option<T>> NotNullAsync<T>(this Task<Option<T>> optionTask)
        {
            ArgumentNullException.ThrowIfNull(optionTask);
            return optionTask.FilterAsync(value => value != null);
        }

        /// <summary>
        /// Returns the optional if it has a value; otherwise returns an optional containing the alternative value created by an asynchronous function.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="option">The optional.</param>
        /// <param name="alternativeFactory">A function creating the alternative value.</param>
        /// <returns>A task producing the resulting optional.</returns>
        public static Task<Option<T>> OrAsync<T>(this Option<T> option, Func<Task<T>> alternativeFactory)
        {
            ArgumentNullException.ThrowIfNull(alternativeFactory);
            if (option.HasValue) return Task.FromResult(option);
            if (!TaskGuard.TryInvokeTask(alternativeFactory, nameof(alternativeFactory), out var alternativeTask, out var exception)) return TaskGuard.FromException<Option<T>>(exception);
            return TaskGuard.TryGetResult(alternativeTask, out var alternative) ? Task.FromResult(alternative.Some()) : Core(alternativeTask);

            static async Task<Option<T>> Core(Task<T> alternativeTask)
            {
                var alternative = await alternativeTask.ConfigureAwait(continueOnCapturedContext: false);
                return alternative.Some();
            }
        }

        /// <summary>
        /// Awaits the optional, then returns the optional if it has a value; otherwise returns an optional containing the alternative value created by a function.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="optionTask">A task producing the optional.</param>
        /// <param name="alternativeFactory">A function creating the alternative value.</param>
        /// <param name="executeOnCapturedContext">Whether to continue on the captured synchronization context after awaiting <paramref name="optionTask"/>. Defaults to false.</param>
        /// <returns>A task producing the resulting optional.</returns>
        public static Task<Option<T>> OrAsync<T>(this Task<Option<T>> optionTask, Func<T> alternativeFactory, bool executeOnCapturedContext = false)
        {
            ArgumentNullException.ThrowIfNull(optionTask);
            ArgumentNullException.ThrowIfNull(alternativeFactory);
            if (!TaskGuard.TryGetResult(optionTask, out var option)) return Core(optionTask, alternativeFactory, executeOnCapturedContext);
            if (option.HasValue) return optionTask;
            return TaskGuard.TryInvoke(alternativeFactory, out var alternative, out var exception)
                ? Task.FromResult(alternative.Some())
                : TaskGuard.FromException<Option<T>>(exception);

            static async Task<Option<T>> Core(Task<Option<T>> optionTask, Func<T> alternativeFactory, bool executeOnCapturedContext)
            {
                var option = await optionTask.ConfigureAwait(executeOnCapturedContext);
                return option.Or(alternativeFactory);
            }
        }

        /// <summary>
        /// Awaits the optional, then returns the optional if it has a value; otherwise returns an optional containing the alternative value created by an asynchronous function.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="optionTask">A task producing the optional.</param>
        /// <param name="alternativeFactory">A function creating the alternative value.</param>
        /// <param name="executeOnCapturedContext">Whether to continue on the captured synchronization context after awaiting <paramref name="optionTask"/>. Defaults to false.</param>
        /// <returns>A task producing the resulting optional.</returns>
        public static Task<Option<T>> OrAsync<T>(this Task<Option<T>> optionTask, Func<Task<T>> alternativeFactory, bool executeOnCapturedContext = false)
        {
            ArgumentNullException.ThrowIfNull(optionTask);
            ArgumentNullException.ThrowIfNull(alternativeFactory);
            if (!TaskGuard.TryGetResult(optionTask, out var option)) return Core(optionTask, alternativeFactory, executeOnCapturedContext);
            return option.HasValue ? optionTask : option.OrAsync(alternativeFactory);

            static async Task<Option<T>> Core(Task<Option<T>> optionTask, Func<Task<T>> alternativeFactory, bool executeOnCapturedContext)
            {
                var option = await optionTask.ConfigureAwait(executeOnCapturedContext);
                return await option.OrAsync(alternativeFactory).ConfigureAwait(continueOnCapturedContext: false);
            }
        }

        /// <summary>
        /// Returns the optional if it has a value; otherwise returns the alternative optional created by an asynchronous function.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="option">The optional.</param>
        /// <param name="alternativeOptionFactory">A function creating the alternative optional.</param>
        /// <returns>A task producing the resulting optional.</returns>
        public static Task<Option<T>> ElseAsync<T>(this Option<T> option, Func<Task<Option<T>>> alternativeOptionFactory)
        {
            ArgumentNullException.ThrowIfNull(alternativeOptionFactory);
            if (option.HasValue) return Task.FromResult(option);
            return TaskGuard.TryInvokeTask(alternativeOptionFactory, nameof(alternativeOptionFactory), out var alternativeOptionTask, out var exception)
                ? alternativeOptionTask
                : TaskGuard.FromException<Option<T>>(exception);
        }

        /// <summary>
        /// Awaits the optional, then returns the optional if it has a value; otherwise returns the alternative optional created by a function.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="optionTask">A task producing the optional.</param>
        /// <param name="alternativeOptionFactory">A function creating the alternative optional.</param>
        /// <param name="executeOnCapturedContext">Whether to continue on the captured synchronization context after awaiting <paramref name="optionTask"/>. Defaults to false.</param>
        /// <returns>A task producing the resulting optional.</returns>
        public static Task<Option<T>> ElseAsync<T>(this Task<Option<T>> optionTask, Func<Option<T>> alternativeOptionFactory, bool executeOnCapturedContext = false)
        {
            ArgumentNullException.ThrowIfNull(optionTask);
            ArgumentNullException.ThrowIfNull(alternativeOptionFactory);
            if (!TaskGuard.TryGetResult(optionTask, out var option)) return Core(optionTask, alternativeOptionFactory, executeOnCapturedContext);
            if (option.HasValue) return optionTask;
            return TaskGuard.TryInvoke(alternativeOptionFactory, out var alternativeOption, out var exception)
                ? CompletedTask.From(alternativeOption)
                : TaskGuard.FromException<Option<T>>(exception);

            static async Task<Option<T>> Core(Task<Option<T>> optionTask, Func<Option<T>> alternativeOptionFactory, bool executeOnCapturedContext)
            {
                var option = await optionTask.ConfigureAwait(executeOnCapturedContext);
                return option.Else(alternativeOptionFactory);
            }
        }

        /// <summary>
        /// Awaits the optional, then returns the optional if it has a value; otherwise returns the alternative optional created by an asynchronous function.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="optionTask">A task producing the optional.</param>
        /// <param name="alternativeOptionFactory">A function creating the alternative optional.</param>
        /// <param name="executeOnCapturedContext">Whether to continue on the captured synchronization context after awaiting <paramref name="optionTask"/>. Defaults to false.</param>
        /// <returns>A task producing the resulting optional.</returns>
        public static Task<Option<T>> ElseAsync<T>(this Task<Option<T>> optionTask, Func<Task<Option<T>>> alternativeOptionFactory, bool executeOnCapturedContext = false)
        {
            ArgumentNullException.ThrowIfNull(optionTask);
            ArgumentNullException.ThrowIfNull(alternativeOptionFactory);
            if (!TaskGuard.TryGetResult(optionTask, out var option)) return Core(optionTask, alternativeOptionFactory, executeOnCapturedContext);
            return option.HasValue ? optionTask : option.ElseAsync(alternativeOptionFactory);

            static async Task<Option<T>> Core(Task<Option<T>> optionTask, Func<Task<Option<T>>> alternativeOptionFactory, bool executeOnCapturedContext)
            {
                var option = await optionTask.ConfigureAwait(executeOnCapturedContext);
                return await option.ElseAsync(alternativeOptionFactory).ConfigureAwait(continueOnCapturedContext: false);
            }
        }

        /// <summary>
        /// Awaits the optional, then attaches an exceptional value to an empty optional.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <param name="optionTask">A task producing the optional.</param>
        /// <param name="exception">The exceptional value to attach.</param>
        /// <returns>A task producing the resulting optional.</returns>
        public static Task<Option<T, TException>> WithExceptionAsync<T, TException>(this Task<Option<T>> optionTask, TException exception) =>
            optionTask.WithExceptionAsync(() => exception);

        /// <summary>
        /// Awaits the optional, then attaches an exceptional value to an empty optional created by a function.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <param name="optionTask">A task producing the optional.</param>
        /// <param name="exceptionFactory">A function creating the exceptional value.</param>
        /// <param name="executeOnCapturedContext">Whether to continue on the captured synchronization context after awaiting <paramref name="optionTask"/>. Defaults to false.</param>
        /// <returns>A task producing the resulting optional.</returns>
        public static Task<Option<T, TException>> WithExceptionAsync<T, TException>(this Task<Option<T>> optionTask, Func<TException> exceptionFactory, bool executeOnCapturedContext = false)
        {
            ArgumentNullException.ThrowIfNull(optionTask);
            ArgumentNullException.ThrowIfNull(exceptionFactory);
            return TaskGuard.TryGetResult(optionTask, out var option)
                ? TaskGuard.Run(static s => s.option.WithException(s.exceptionFactory), (option, exceptionFactory))
                : Core(optionTask, exceptionFactory, executeOnCapturedContext);

            static async Task<Option<T, TException>> Core(Task<Option<T>> optionTask, Func<TException> exceptionFactory, bool executeOnCapturedContext)
            {
                var option = await optionTask.ConfigureAwait(executeOnCapturedContext);
                return option.WithException(exceptionFactory);
            }
        }

        /// <summary>
        /// Awaits the optional, then flattens a nested optional.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="optionTask">A task producing the optional.</param>
        /// <returns>A task producing the resulting optional.</returns>
        public static Task<Option<T>> FlattenAsync<T>(this Task<Option<Option<T>>> optionTask)
        {
            ArgumentNullException.ThrowIfNull(optionTask);
            return TaskGuard.TryGetResult(optionTask, out var option) ? CompletedTask.From(option.Flatten()) : Core(optionTask);

            static async Task<Option<T>> Core(Task<Option<Option<T>>> optionTask)
            {
                var option = await optionTask.ConfigureAwait(continueOnCapturedContext: false);
                return option.Flatten();
            }
        }
    }
}
