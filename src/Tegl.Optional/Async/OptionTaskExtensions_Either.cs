namespace Tegl.Optional.Async
{
    /// <summary>
    /// Asynchronous combinators for <see cref="Option{T}"/> and <see cref="Option{T, TException}"/>, on optionals and on tasks producing optionals.
    /// </summary>
    public static partial class OptionTaskExtensions
    {
        /// <summary>
        /// Transforms the value, if present, using an asynchronous function.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <typeparam name="TResult">The type of the resulting value.</typeparam>
        /// <param name="option">The optional.</param>
        /// <param name="mapping">The function used to transform the value.</param>
        /// <returns>A task producing the resulting optional.</returns>
        public static Task<Option<TResult, TException>> MapAsync<T, TException, TResult>(this Option<T, TException> option, Func<T, Task<TResult>> mapping)
        {
            ArgumentNullException.ThrowIfNull(mapping);
            if (!option.HasValue) return Task.FromResult(Option.None<TResult, TException>(option.Exception));
            if (!TaskGuard.TryInvokeTask(mapping, option.Value, nameof(mapping), out var resultTask, out var exception)) return TaskGuard.FromException<Option<TResult, TException>>(exception);
            return TaskGuard.TryGetResult(resultTask, out var result) ? Task.FromResult(result.Some<TResult, TException>()) : Core(resultTask);

            static async Task<Option<TResult, TException>> Core(Task<TResult> resultTask)
            {
                var result = await resultTask.ConfigureAwait(continueOnCapturedContext: false);
                return result.Some<TResult, TException>();
            }
        }

        /// <summary>
        /// Awaits the optional, then transforms the value, if present, using a function.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <typeparam name="TResult">The type of the resulting value.</typeparam>
        /// <param name="optionTask">A task producing the optional.</param>
        /// <param name="mapping">The function used to transform the value.</param>
        /// <param name="executeOnCapturedContext">Whether to continue on the captured synchronization context after awaiting <paramref name="optionTask"/>. Defaults to false.</param>
        /// <returns>A task producing the resulting optional.</returns>
        public static Task<Option<TResult, TException>> MapAsync<T, TException, TResult>(this Task<Option<T, TException>> optionTask, Func<T, TResult> mapping, bool executeOnCapturedContext = false)
        {
            ArgumentNullException.ThrowIfNull(optionTask);
            ArgumentNullException.ThrowIfNull(mapping);
            return TaskGuard.TryGetResult(optionTask, out var option)
                ? TaskGuard.Run(static s => s.option.Map(s.mapping), (option, mapping))
                : Core(optionTask, mapping, executeOnCapturedContext);

            static async Task<Option<TResult, TException>> Core(Task<Option<T, TException>> optionTask, Func<T, TResult> mapping, bool executeOnCapturedContext)
            {
                var option = await optionTask.ConfigureAwait(executeOnCapturedContext);
                return option.Map(mapping);
            }
        }

        /// <summary>
        /// Awaits the optional, then transforms the value, if present, using an asynchronous function.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <typeparam name="TResult">The type of the resulting value.</typeparam>
        /// <param name="optionTask">A task producing the optional.</param>
        /// <param name="mapping">The function used to transform the value.</param>
        /// <param name="executeOnCapturedContext">Whether to continue on the captured synchronization context after awaiting <paramref name="optionTask"/>. Defaults to false.</param>
        /// <returns>A task producing the resulting optional.</returns>
        public static Task<Option<TResult, TException>> MapAsync<T, TException, TResult>(this Task<Option<T, TException>> optionTask, Func<T, Task<TResult>> mapping, bool executeOnCapturedContext = false)
        {
            ArgumentNullException.ThrowIfNull(optionTask);
            ArgumentNullException.ThrowIfNull(mapping);
            return TaskGuard.TryGetResult(optionTask, out var option) ? option.MapAsync(mapping) : Core(optionTask, mapping, executeOnCapturedContext);

            static async Task<Option<TResult, TException>> Core(Task<Option<T, TException>> optionTask, Func<T, Task<TResult>> mapping, bool executeOnCapturedContext)
            {
                var option = await optionTask.ConfigureAwait(executeOnCapturedContext);
                return await option.MapAsync(mapping).ConfigureAwait(continueOnCapturedContext: false);
            }
        }

        /// <summary>
        /// Transforms the exceptional value, if present, using an asynchronous function.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <typeparam name="TExceptionResult">The type of the resulting exceptional value.</typeparam>
        /// <param name="option">The optional.</param>
        /// <param name="mapping">The function used to transform the value.</param>
        /// <returns>A task producing the resulting optional.</returns>
        public static Task<Option<T, TExceptionResult>> MapExceptionAsync<T, TException, TExceptionResult>(this Option<T, TException> option, Func<TException, Task<TExceptionResult>> mapping)
        {
            ArgumentNullException.ThrowIfNull(mapping);
            if (option.HasValue) return Task.FromResult(Option.Some<T, TExceptionResult>(option.Value));
            if (!TaskGuard.TryInvokeTask(mapping, option.Exception, nameof(mapping), out var resultTask, out var exception)) return TaskGuard.FromException<Option<T, TExceptionResult>>(exception);
            return TaskGuard.TryGetResult(resultTask, out var result) ? Task.FromResult(Option.None<T, TExceptionResult>(result)) : Core(resultTask);

            static async Task<Option<T, TExceptionResult>> Core(Task<TExceptionResult> resultTask)
            {
                var result = await resultTask.ConfigureAwait(continueOnCapturedContext: false);
                return Option.None<T, TExceptionResult>(result);
            }
        }

        /// <summary>
        /// Awaits the optional, then transforms the exceptional value, if present, using a function.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <typeparam name="TExceptionResult">The type of the resulting exceptional value.</typeparam>
        /// <param name="optionTask">A task producing the optional.</param>
        /// <param name="mapping">The function used to transform the value.</param>
        /// <param name="executeOnCapturedContext">Whether to continue on the captured synchronization context after awaiting <paramref name="optionTask"/>. Defaults to false.</param>
        /// <returns>A task producing the resulting optional.</returns>
        public static Task<Option<T, TExceptionResult>> MapExceptionAsync<T, TException, TExceptionResult>(this Task<Option<T, TException>> optionTask, Func<TException, TExceptionResult> mapping, bool executeOnCapturedContext = false)
        {
            ArgumentNullException.ThrowIfNull(optionTask);
            ArgumentNullException.ThrowIfNull(mapping);
            return TaskGuard.TryGetResult(optionTask, out var option)
                ? TaskGuard.Run(static s => s.option.MapException(s.mapping), (option, mapping))
                : Core(optionTask, mapping, executeOnCapturedContext);

            static async Task<Option<T, TExceptionResult>> Core(Task<Option<T, TException>> optionTask, Func<TException, TExceptionResult> mapping, bool executeOnCapturedContext)
            {
                var option = await optionTask.ConfigureAwait(executeOnCapturedContext);
                return option.MapException(mapping);
            }
        }

        /// <summary>
        /// Awaits the optional, then transforms the exceptional value, if present, using an asynchronous function.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <typeparam name="TExceptionResult">The type of the resulting exceptional value.</typeparam>
        /// <param name="optionTask">A task producing the optional.</param>
        /// <param name="mapping">The function used to transform the value.</param>
        /// <param name="executeOnCapturedContext">Whether to continue on the captured synchronization context after awaiting <paramref name="optionTask"/>. Defaults to false.</param>
        /// <returns>A task producing the resulting optional.</returns>
        public static Task<Option<T, TExceptionResult>> MapExceptionAsync<T, TException, TExceptionResult>(this Task<Option<T, TException>> optionTask, Func<TException, Task<TExceptionResult>> mapping, bool executeOnCapturedContext = false)
        {
            ArgumentNullException.ThrowIfNull(optionTask);
            ArgumentNullException.ThrowIfNull(mapping);
            return TaskGuard.TryGetResult(optionTask, out var option) ? option.MapExceptionAsync(mapping) : Core(optionTask, mapping, executeOnCapturedContext);

            static async Task<Option<T, TExceptionResult>> Core(Task<Option<T, TException>> optionTask, Func<TException, Task<TExceptionResult>> mapping, bool executeOnCapturedContext)
            {
                var option = await optionTask.ConfigureAwait(executeOnCapturedContext);
                return await option.MapExceptionAsync(mapping).ConfigureAwait(continueOnCapturedContext: false);
            }
        }

        /// <summary>
        /// Transforms the value, if present, into another optional using an asynchronous function.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <typeparam name="TResult">The type of the resulting value.</typeparam>
        /// <param name="option">The optional.</param>
        /// <param name="mapping">The function used to transform the value.</param>
        /// <returns>A task producing the resulting optional.</returns>
        public static Task<Option<TResult, TException>> FlatMapAsync<T, TException, TResult>(this Option<T, TException> option, Func<T, Task<Option<TResult, TException>>> mapping)
        {
            ArgumentNullException.ThrowIfNull(mapping);
            if (!option.HasValue) return Task.FromResult(Option.None<TResult, TException>(option.Exception));
            return TaskGuard.TryInvokeTask(mapping, option.Value, nameof(mapping), out var resultOptionTask, out var exception)
                ? resultOptionTask
                : TaskGuard.FromException<Option<TResult, TException>>(exception);
        }

        /// <summary>
        /// Awaits the optional, then transforms the value, if present, into another optional using a function.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <typeparam name="TResult">The type of the resulting value.</typeparam>
        /// <param name="optionTask">A task producing the optional.</param>
        /// <param name="mapping">The function used to transform the value.</param>
        /// <param name="executeOnCapturedContext">Whether to continue on the captured synchronization context after awaiting <paramref name="optionTask"/>. Defaults to false.</param>
        /// <returns>A task producing the resulting optional.</returns>
        public static Task<Option<TResult, TException>> FlatMapAsync<T, TException, TResult>(this Task<Option<T, TException>> optionTask, Func<T, Option<TResult, TException>> mapping, bool executeOnCapturedContext = false)
        {
            ArgumentNullException.ThrowIfNull(optionTask);
            ArgumentNullException.ThrowIfNull(mapping);
            return TaskGuard.TryGetResult(optionTask, out var option)
                ? TaskGuard.Run(static s => s.option.FlatMap(s.mapping), (option, mapping))
                : Core(optionTask, mapping, executeOnCapturedContext);

            static async Task<Option<TResult, TException>> Core(Task<Option<T, TException>> optionTask, Func<T, Option<TResult, TException>> mapping, bool executeOnCapturedContext)
            {
                var option = await optionTask.ConfigureAwait(executeOnCapturedContext);
                return option.FlatMap(mapping);
            }
        }

        /// <summary>
        /// Awaits the optional, then transforms the value, if present, into another optional using an asynchronous function.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <typeparam name="TResult">The type of the resulting value.</typeparam>
        /// <param name="optionTask">A task producing the optional.</param>
        /// <param name="mapping">The function used to transform the value.</param>
        /// <param name="executeOnCapturedContext">Whether to continue on the captured synchronization context after awaiting <paramref name="optionTask"/>. Defaults to false.</param>
        /// <returns>A task producing the resulting optional.</returns>
        public static Task<Option<TResult, TException>> FlatMapAsync<T, TException, TResult>(this Task<Option<T, TException>> optionTask, Func<T, Task<Option<TResult, TException>>> mapping, bool executeOnCapturedContext = false)
        {
            ArgumentNullException.ThrowIfNull(optionTask);
            ArgumentNullException.ThrowIfNull(mapping);
            return TaskGuard.TryGetResult(optionTask, out var option) ? option.FlatMapAsync(mapping) : Core(optionTask, mapping, executeOnCapturedContext);

            static async Task<Option<TResult, TException>> Core(Task<Option<T, TException>> optionTask, Func<T, Task<Option<TResult, TException>>> mapping, bool executeOnCapturedContext)
            {
                var option = await optionTask.ConfigureAwait(executeOnCapturedContext);
                return await option.FlatMapAsync(mapping).ConfigureAwait(continueOnCapturedContext: false);
            }
        }

        /// <summary>
        /// Transforms the value, if present, into another optional using an asynchronous function.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <typeparam name="TResult">The type of the resulting value.</typeparam>
        /// <param name="option">The optional.</param>
        /// <param name="mapping">The function used to transform the value.</param>
        /// <param name="exception">The exceptional value to attach.</param>
        /// <returns>A task producing the resulting optional.</returns>
        public static Task<Option<TResult, TException>> FlatMapAsync<T, TException, TResult>(this Option<T, TException> option, Func<T, Task<Option<TResult>>> mapping, TException exception) =>
            option.FlatMapAsync(mapping, () => exception);

        /// <summary>
        /// Transforms the value, if present, into another optional using an asynchronous function.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <typeparam name="TResult">The type of the resulting value.</typeparam>
        /// <param name="option">The optional.</param>
        /// <param name="mapping">The function used to transform the value.</param>
        /// <param name="exceptionFactory">A function creating the exceptional value.</param>
        /// <returns>A task producing the resulting optional.</returns>
        public static Task<Option<TResult, TException>> FlatMapAsync<T, TException, TResult>(this Option<T, TException> option, Func<T, Task<Option<TResult>>> mapping, Func<TException> exceptionFactory)
        {
            ArgumentNullException.ThrowIfNull(mapping);
            ArgumentNullException.ThrowIfNull(exceptionFactory);
            if (!option.HasValue) return Task.FromResult(Option.None<TResult, TException>(option.Exception));
            if (!TaskGuard.TryInvokeTask(mapping, option.Value, nameof(mapping), out var resultOptionTask, out var exception)) return TaskGuard.FromException<Option<TResult, TException>>(exception);
            return TaskGuard.TryGetResult(resultOptionTask, out var resultOption)
                ? TaskGuard.Run(static s => s.resultOption.WithException(s.exceptionFactory), (resultOption, exceptionFactory))
                : Core(resultOptionTask, exceptionFactory);

            static async Task<Option<TResult, TException>> Core(Task<Option<TResult>> resultOptionTask, Func<TException> exceptionFactory)
            {
                var resultOption = await resultOptionTask.ConfigureAwait(continueOnCapturedContext: false);
                return resultOption.WithException(exceptionFactory);
            }
        }

        /// <summary>
        /// Awaits the optional, then transforms the value, if present, into another optional using a function.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <typeparam name="TResult">The type of the resulting value.</typeparam>
        /// <param name="optionTask">A task producing the optional.</param>
        /// <param name="mapping">The function used to transform the value.</param>
        /// <param name="exception">The exceptional value to attach.</param>
        /// <param name="executeOnCapturedContext">Whether to continue on the captured synchronization context after awaiting <paramref name="optionTask"/>. Defaults to false.</param>
        /// <returns>A task producing the resulting optional.</returns>
        public static Task<Option<TResult, TException>> FlatMapAsync<T, TException, TResult>(this Task<Option<T, TException>> optionTask, Func<T, Option<TResult>> mapping, TException exception, bool executeOnCapturedContext = false) =>
            optionTask.FlatMapAsync(mapping, () => exception, executeOnCapturedContext);

        /// <summary>
        /// Awaits the optional, then transforms the value, if present, into another optional using a function.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <typeparam name="TResult">The type of the resulting value.</typeparam>
        /// <param name="optionTask">A task producing the optional.</param>
        /// <param name="mapping">The function used to transform the value.</param>
        /// <param name="exceptionFactory">A function creating the exceptional value.</param>
        /// <param name="executeOnCapturedContext">Whether to continue on the captured synchronization context after awaiting <paramref name="optionTask"/>. Defaults to false.</param>
        /// <returns>A task producing the resulting optional.</returns>
        public static Task<Option<TResult, TException>> FlatMapAsync<T, TException, TResult>(this Task<Option<T, TException>> optionTask, Func<T, Option<TResult>> mapping, Func<TException> exceptionFactory, bool executeOnCapturedContext = false)
        {
            ArgumentNullException.ThrowIfNull(optionTask);
            ArgumentNullException.ThrowIfNull(mapping);
            ArgumentNullException.ThrowIfNull(exceptionFactory);
            return TaskGuard.TryGetResult(optionTask, out var option)
                ? TaskGuard.Run(static s => s.option.FlatMap(s.mapping, s.exceptionFactory), (option, mapping, exceptionFactory))
                : Core(optionTask, mapping, exceptionFactory, executeOnCapturedContext);

            static async Task<Option<TResult, TException>> Core(Task<Option<T, TException>> optionTask, Func<T, Option<TResult>> mapping, Func<TException> exceptionFactory, bool executeOnCapturedContext)
            {
                var option = await optionTask.ConfigureAwait(executeOnCapturedContext);
                return option.FlatMap(mapping, exceptionFactory);
            }
        }

        /// <summary>
        /// Awaits the optional, then transforms the value, if present, into another optional using an asynchronous function.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <typeparam name="TResult">The type of the resulting value.</typeparam>
        /// <param name="optionTask">A task producing the optional.</param>
        /// <param name="mapping">The function used to transform the value.</param>
        /// <param name="exception">The exceptional value to attach.</param>
        /// <param name="executeOnCapturedContext">Whether to continue on the captured synchronization context after awaiting <paramref name="optionTask"/>. Defaults to false.</param>
        /// <returns>A task producing the resulting optional.</returns>
        public static Task<Option<TResult, TException>> FlatMapAsync<T, TException, TResult>(this Task<Option<T, TException>> optionTask, Func<T, Task<Option<TResult>>> mapping, TException exception, bool executeOnCapturedContext = false) =>
            optionTask.FlatMapAsync(mapping, () => exception, executeOnCapturedContext);

        /// <summary>
        /// Awaits the optional, then transforms the value, if present, into another optional using an asynchronous function.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <typeparam name="TResult">The type of the resulting value.</typeparam>
        /// <param name="optionTask">A task producing the optional.</param>
        /// <param name="mapping">The function used to transform the value.</param>
        /// <param name="exceptionFactory">A function creating the exceptional value.</param>
        /// <param name="executeOnCapturedContext">Whether to continue on the captured synchronization context after awaiting <paramref name="optionTask"/>. Defaults to false.</param>
        /// <returns>A task producing the resulting optional.</returns>
        public static Task<Option<TResult, TException>> FlatMapAsync<T, TException, TResult>(this Task<Option<T, TException>> optionTask, Func<T, Task<Option<TResult>>> mapping, Func<TException> exceptionFactory, bool executeOnCapturedContext = false)
        {
            ArgumentNullException.ThrowIfNull(optionTask);
            ArgumentNullException.ThrowIfNull(mapping);
            ArgumentNullException.ThrowIfNull(exceptionFactory);
            return TaskGuard.TryGetResult(optionTask, out var option)
                ? option.FlatMapAsync(mapping, exceptionFactory)
                : Core(optionTask, mapping, exceptionFactory, executeOnCapturedContext);

            static async Task<Option<TResult, TException>> Core(Task<Option<T, TException>> optionTask, Func<T, Task<Option<TResult>>> mapping, Func<TException> exceptionFactory, bool executeOnCapturedContext)
            {
                var option = await optionTask.ConfigureAwait(executeOnCapturedContext);
                return await option.FlatMapAsync(mapping, exceptionFactory).ConfigureAwait(continueOnCapturedContext: false);
            }
        }

        /// <summary>
        /// Replaces the value with the given exceptional value if it does not satisfy an asynchronous predicate.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <param name="option">The optional.</param>
        /// <param name="predicate">The predicate the value must satisfy.</param>
        /// <param name="exception">The exceptional value to attach.</param>
        /// <returns>A task producing the resulting optional.</returns>
        public static Task<Option<T, TException>> FilterAsync<T, TException>(this Option<T, TException> option, Func<T, Task<bool>> predicate, TException exception) =>
            option.FilterAsync(predicate, () => exception);

        /// <summary>
        /// Replaces the value with the given exceptional value if it does not satisfy an asynchronous predicate.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <param name="option">The optional.</param>
        /// <param name="predicate">The predicate the value must satisfy.</param>
        /// <param name="exceptionFactory">A function creating the exceptional value.</param>
        /// <returns>A task producing the resulting optional.</returns>
        public static Task<Option<T, TException>> FilterAsync<T, TException>(this Option<T, TException> option, Func<T, Task<bool>> predicate, Func<TException> exceptionFactory)
        {
            ArgumentNullException.ThrowIfNull(predicate);
            ArgumentNullException.ThrowIfNull(exceptionFactory);
            if (!option.HasValue) return Task.FromResult(option);
            if (!TaskGuard.TryInvokeTask(predicate, option.Value, nameof(predicate), out var predicateTask, out var exception)) return TaskGuard.FromException<Option<T, TException>>(exception);
            return TaskGuard.TryGetResult(predicateTask, out var condition)
                ? TaskGuard.Run(static s => s.option.Filter(s.condition, s.exceptionFactory), (option, condition, exceptionFactory))
                : Core(option, predicateTask, exceptionFactory);

            static async Task<Option<T, TException>> Core(Option<T, TException> option, Task<bool> predicateTask, Func<TException> exceptionFactory)
            {
                var condition = await predicateTask.ConfigureAwait(continueOnCapturedContext: false);
                return option.Filter(condition, exceptionFactory);
            }
        }

        /// <summary>
        /// Awaits the optional, then replaces the value with the given exceptional value if it does not satisfy a predicate.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <param name="optionTask">A task producing the optional.</param>
        /// <param name="predicate">The predicate the value must satisfy.</param>
        /// <param name="exception">The exceptional value to attach.</param>
        /// <param name="executeOnCapturedContext">Whether to continue on the captured synchronization context after awaiting <paramref name="optionTask"/>. Defaults to false.</param>
        /// <returns>A task producing the resulting optional.</returns>
        public static Task<Option<T, TException>> FilterAsync<T, TException>(this Task<Option<T, TException>> optionTask, Func<T, bool> predicate, TException exception, bool executeOnCapturedContext = false) =>
            optionTask.FilterAsync(predicate, () => exception, executeOnCapturedContext);

        /// <summary>
        /// Awaits the optional, then replaces the value with the given exceptional value if it does not satisfy a predicate.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <param name="optionTask">A task producing the optional.</param>
        /// <param name="predicate">The predicate the value must satisfy.</param>
        /// <param name="exceptionFactory">A function creating the exceptional value.</param>
        /// <param name="executeOnCapturedContext">Whether to continue on the captured synchronization context after awaiting <paramref name="optionTask"/>. Defaults to false.</param>
        /// <returns>A task producing the resulting optional.</returns>
        public static Task<Option<T, TException>> FilterAsync<T, TException>(this Task<Option<T, TException>> optionTask, Func<T, bool> predicate, Func<TException> exceptionFactory, bool executeOnCapturedContext = false)
        {
            ArgumentNullException.ThrowIfNull(optionTask);
            ArgumentNullException.ThrowIfNull(predicate);
            ArgumentNullException.ThrowIfNull(exceptionFactory);
            if (!TaskGuard.TryGetResult(optionTask, out var option)) return Core(optionTask, predicate, exceptionFactory, executeOnCapturedContext);
            if (!option.HasValue) return optionTask;
            if (!TaskGuard.TryInvoke(predicate, option.Value, out var condition, out var exception)) return TaskGuard.FromException<Option<T, TException>>(exception);
            return condition ? optionTask : TaskGuard.Run(static exceptionFactory => Option.None<T, TException>(exceptionFactory()), exceptionFactory);

            static async Task<Option<T, TException>> Core(Task<Option<T, TException>> optionTask, Func<T, bool> predicate, Func<TException> exceptionFactory, bool executeOnCapturedContext)
            {
                var option = await optionTask.ConfigureAwait(executeOnCapturedContext);
                return option.Filter(predicate, exceptionFactory);
            }
        }

        /// <summary>
        /// Awaits the optional, then replaces the value with the given exceptional value if it does not satisfy an asynchronous predicate.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <param name="optionTask">A task producing the optional.</param>
        /// <param name="predicate">The predicate the value must satisfy.</param>
        /// <param name="exception">The exceptional value to attach.</param>
        /// <param name="executeOnCapturedContext">Whether to continue on the captured synchronization context after awaiting <paramref name="optionTask"/>. Defaults to false.</param>
        /// <returns>A task producing the resulting optional.</returns>
        public static Task<Option<T, TException>> FilterAsync<T, TException>(this Task<Option<T, TException>> optionTask, Func<T, Task<bool>> predicate, TException exception, bool executeOnCapturedContext = false) =>
            optionTask.FilterAsync(predicate, () => exception, executeOnCapturedContext);

        /// <summary>
        /// Awaits the optional, then replaces the value with the given exceptional value if it does not satisfy an asynchronous predicate.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <param name="optionTask">A task producing the optional.</param>
        /// <param name="predicate">The predicate the value must satisfy.</param>
        /// <param name="exceptionFactory">A function creating the exceptional value.</param>
        /// <param name="executeOnCapturedContext">Whether to continue on the captured synchronization context after awaiting <paramref name="optionTask"/>. Defaults to false.</param>
        /// <returns>A task producing the resulting optional.</returns>
        public static Task<Option<T, TException>> FilterAsync<T, TException>(this Task<Option<T, TException>> optionTask, Func<T, Task<bool>> predicate, Func<TException> exceptionFactory, bool executeOnCapturedContext = false)
        {
            ArgumentNullException.ThrowIfNull(optionTask);
            ArgumentNullException.ThrowIfNull(predicate);
            ArgumentNullException.ThrowIfNull(exceptionFactory);
            return TaskGuard.TryGetResult(optionTask, out var option)
                ? option.FilterAsync(predicate, exceptionFactory)
                : Core(optionTask, predicate, exceptionFactory, executeOnCapturedContext);

            static async Task<Option<T, TException>> Core(Task<Option<T, TException>> optionTask, Func<T, Task<bool>> predicate, Func<TException> exceptionFactory, bool executeOnCapturedContext)
            {
                var option = await optionTask.ConfigureAwait(executeOnCapturedContext);
                return await option.FilterAsync(predicate, exceptionFactory).ConfigureAwait(continueOnCapturedContext: false);
            }
        }

        /// <summary>
        /// Awaits the optional, then replaces the value with the given exceptional value if it is null.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <param name="optionTask">A task producing the optional.</param>
        /// <param name="exception">The exceptional value to attach.</param>
        /// <returns>A task producing the resulting optional.</returns>
        public static Task<Option<T, TException>> NotNullAsync<T, TException>(this Task<Option<T, TException>> optionTask, TException exception) =>
            optionTask.NotNullAsync(() => exception);

        /// <summary>
        /// Awaits the optional, then replaces the value with the given exceptional value if it is null.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <param name="optionTask">A task producing the optional.</param>
        /// <param name="exceptionFactory">A function creating the exceptional value.</param>
        /// <returns>A task producing the resulting optional.</returns>
        public static Task<Option<T, TException>> NotNullAsync<T, TException>(this Task<Option<T, TException>> optionTask, Func<TException> exceptionFactory)
        {
            ArgumentNullException.ThrowIfNull(optionTask);
            ArgumentNullException.ThrowIfNull(exceptionFactory);
            return optionTask.FilterAsync(value => value != null, exceptionFactory);
        }

        /// <summary>
        /// Returns the optional if it has a value; otherwise returns an optional containing the alternative value created by an asynchronous function.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <param name="option">The optional.</param>
        /// <param name="alternativeFactory">A function creating the alternative value.</param>
        /// <returns>A task producing the resulting optional.</returns>
        public static Task<Option<T, TException>> OrAsync<T, TException>(this Option<T, TException> option, Func<Task<T>> alternativeFactory)
        {
            ArgumentNullException.ThrowIfNull(alternativeFactory);
            if (option.HasValue) return Task.FromResult(option);
            if (!TaskGuard.TryInvokeTask(alternativeFactory, nameof(alternativeFactory), out var alternativeTask, out var exception)) return TaskGuard.FromException<Option<T, TException>>(exception);
            return TaskGuard.TryGetResult(alternativeTask, out var alternative) ? Task.FromResult(alternative.Some<T, TException>()) : Core(alternativeTask);

            static async Task<Option<T, TException>> Core(Task<T> alternativeTask)
            {
                var alternative = await alternativeTask.ConfigureAwait(continueOnCapturedContext: false);
                return alternative.Some<T, TException>();
            }
        }

        /// <summary>
        /// Awaits the optional, then returns the optional if it has a value; otherwise returns an optional containing the alternative value created by a function.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <param name="optionTask">A task producing the optional.</param>
        /// <param name="alternativeFactory">A function creating the alternative value.</param>
        /// <param name="executeOnCapturedContext">Whether to continue on the captured synchronization context after awaiting <paramref name="optionTask"/>. Defaults to false.</param>
        /// <returns>A task producing the resulting optional.</returns>
        public static Task<Option<T, TException>> OrAsync<T, TException>(this Task<Option<T, TException>> optionTask, Func<T> alternativeFactory, bool executeOnCapturedContext = false)
        {
            ArgumentNullException.ThrowIfNull(optionTask);
            ArgumentNullException.ThrowIfNull(alternativeFactory);
            if (!TaskGuard.TryGetResult(optionTask, out var option)) return Core(optionTask, alternativeFactory, executeOnCapturedContext);
            if (option.HasValue) return optionTask;
            return TaskGuard.TryInvoke(alternativeFactory, out var alternative, out var exception)
                ? Task.FromResult(alternative.Some<T, TException>())
                : TaskGuard.FromException<Option<T, TException>>(exception);

            static async Task<Option<T, TException>> Core(Task<Option<T, TException>> optionTask, Func<T> alternativeFactory, bool executeOnCapturedContext)
            {
                var option = await optionTask.ConfigureAwait(executeOnCapturedContext);
                return option.Or(alternativeFactory);
            }
        }

        /// <summary>
        /// Awaits the optional, then returns the optional if it has a value; otherwise returns an optional containing the alternative value created by an asynchronous function.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <param name="optionTask">A task producing the optional.</param>
        /// <param name="alternativeFactory">A function creating the alternative value.</param>
        /// <param name="executeOnCapturedContext">Whether to continue on the captured synchronization context after awaiting <paramref name="optionTask"/>. Defaults to false.</param>
        /// <returns>A task producing the resulting optional.</returns>
        public static Task<Option<T, TException>> OrAsync<T, TException>(this Task<Option<T, TException>> optionTask, Func<Task<T>> alternativeFactory, bool executeOnCapturedContext = false)
        {
            ArgumentNullException.ThrowIfNull(optionTask);
            ArgumentNullException.ThrowIfNull(alternativeFactory);
            if (!TaskGuard.TryGetResult(optionTask, out var option)) return Core(optionTask, alternativeFactory, executeOnCapturedContext);
            return option.HasValue ? optionTask : option.OrAsync(alternativeFactory);

            static async Task<Option<T, TException>> Core(Task<Option<T, TException>> optionTask, Func<Task<T>> alternativeFactory, bool executeOnCapturedContext)
            {
                var option = await optionTask.ConfigureAwait(executeOnCapturedContext);
                return await option.OrAsync(alternativeFactory).ConfigureAwait(continueOnCapturedContext: false);
            }
        }

        /// <summary>
        /// Returns the optional if it has a value; otherwise returns the alternative optional created by an asynchronous function.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <param name="option">The optional.</param>
        /// <param name="alternativeOptionFactory">A function creating the alternative optional.</param>
        /// <returns>A task producing the resulting optional.</returns>
        public static Task<Option<T, TException>> ElseAsync<T, TException>(this Option<T, TException> option, Func<Task<Option<T, TException>>> alternativeOptionFactory)
        {
            ArgumentNullException.ThrowIfNull(alternativeOptionFactory);
            if (option.HasValue) return Task.FromResult(option);
            return TaskGuard.TryInvokeTask(alternativeOptionFactory, nameof(alternativeOptionFactory), out var alternativeOptionTask, out var exception)
                ? alternativeOptionTask
                : TaskGuard.FromException<Option<T, TException>>(exception);
        }

        /// <summary>
        /// Awaits the optional, then returns the optional if it has a value; otherwise returns the alternative optional created by a function.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <param name="optionTask">A task producing the optional.</param>
        /// <param name="alternativeOptionFactory">A function creating the alternative optional.</param>
        /// <param name="executeOnCapturedContext">Whether to continue on the captured synchronization context after awaiting <paramref name="optionTask"/>. Defaults to false.</param>
        /// <returns>A task producing the resulting optional.</returns>
        public static Task<Option<T, TException>> ElseAsync<T, TException>(this Task<Option<T, TException>> optionTask, Func<Option<T, TException>> alternativeOptionFactory, bool executeOnCapturedContext = false)
        {
            ArgumentNullException.ThrowIfNull(optionTask);
            ArgumentNullException.ThrowIfNull(alternativeOptionFactory);
            if (!TaskGuard.TryGetResult(optionTask, out var option)) return Core(optionTask, alternativeOptionFactory, executeOnCapturedContext);
            if (option.HasValue) return optionTask;
            return TaskGuard.TryInvoke(alternativeOptionFactory, out var alternativeOption, out var exception)
                ? Task.FromResult(alternativeOption)
                : TaskGuard.FromException<Option<T, TException>>(exception);

            static async Task<Option<T, TException>> Core(Task<Option<T, TException>> optionTask, Func<Option<T, TException>> alternativeOptionFactory, bool executeOnCapturedContext)
            {
                var option = await optionTask.ConfigureAwait(executeOnCapturedContext);
                return option.Else(alternativeOptionFactory);
            }
        }

        /// <summary>
        /// Awaits the optional, then returns the optional if it has a value; otherwise returns the alternative optional created by an asynchronous function.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <param name="optionTask">A task producing the optional.</param>
        /// <param name="alternativeOptionFactory">A function creating the alternative optional.</param>
        /// <param name="executeOnCapturedContext">Whether to continue on the captured synchronization context after awaiting <paramref name="optionTask"/>. Defaults to false.</param>
        /// <returns>A task producing the resulting optional.</returns>
        public static Task<Option<T, TException>> ElseAsync<T, TException>(this Task<Option<T, TException>> optionTask, Func<Task<Option<T, TException>>> alternativeOptionFactory, bool executeOnCapturedContext = false)
        {
            ArgumentNullException.ThrowIfNull(optionTask);
            ArgumentNullException.ThrowIfNull(alternativeOptionFactory);
            if (!TaskGuard.TryGetResult(optionTask, out var option)) return Core(optionTask, alternativeOptionFactory, executeOnCapturedContext);
            return option.HasValue ? optionTask : option.ElseAsync(alternativeOptionFactory);

            static async Task<Option<T, TException>> Core(Task<Option<T, TException>> optionTask, Func<Task<Option<T, TException>>> alternativeOptionFactory, bool executeOnCapturedContext)
            {
                var option = await optionTask.ConfigureAwait(executeOnCapturedContext);
                return await option.ElseAsync(alternativeOptionFactory).ConfigureAwait(continueOnCapturedContext: false);
            }
        }

        /// <summary>
        /// Awaits the optional, then discards the exceptional value.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <param name="optionTask">A task producing the optional.</param>
        /// <returns>A task producing the resulting optional.</returns>
        public static Task<Option<T>> WithoutExceptionAsync<T, TException>(this Task<Option<T, TException>> optionTask)
        {
            ArgumentNullException.ThrowIfNull(optionTask);
            return TaskGuard.TryGetResult(optionTask, out var option) ? CompletedTask.From(option.WithoutException()) : Core(optionTask);

            static async Task<Option<T>> Core(Task<Option<T, TException>> optionTask)
            {
                var option = await optionTask.ConfigureAwait(continueOnCapturedContext: false);
                return option.WithoutException();
            }
        }

        /// <summary>
        /// Awaits the optional, then flattens a nested optional.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <param name="optionTask">A task producing the optional.</param>
        /// <returns>A task producing the resulting optional.</returns>
        public static Task<Option<T, TException>> FlattenAsync<T, TException>(this Task<Option<Option<T, TException>, TException>> optionTask)
        {
            ArgumentNullException.ThrowIfNull(optionTask);
            return TaskGuard.TryGetResult(optionTask, out var option) ? Task.FromResult(option.Flatten()) : Core(optionTask);

            static async Task<Option<T, TException>> Core(Task<Option<Option<T, TException>, TException>> optionTask)
            {
                var option = await optionTask.ConfigureAwait(continueOnCapturedContext: false);
                return option.Flatten();
            }
        }
    }
}
