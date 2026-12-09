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
            return option.HasValue ? Core(option.Value, mapping) : Task.FromResult(Option.None<TResult, TException>(option.Exception));

            static async Task<Option<TResult, TException>> Core(T value, Func<T, Task<TResult>> mapping)
            {
                var resultTask = TaskGuard.NotNull(mapping(value), nameof(mapping));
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
            return Core(optionTask, mapping, executeOnCapturedContext);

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
            return Core(optionTask, mapping, executeOnCapturedContext);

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
            return option.HasValue ? Task.FromResult(Option.Some<T, TExceptionResult>(option.Value)) : Core(option.Exception, mapping);

            static async Task<Option<T, TExceptionResult>> Core(TException exception, Func<TException, Task<TExceptionResult>> mapping)
            {
                var resultTask = TaskGuard.NotNull(mapping(exception), nameof(mapping));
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
            return Core(optionTask, mapping, executeOnCapturedContext);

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
            return Core(optionTask, mapping, executeOnCapturedContext);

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
            return option.HasValue ? Core(option.Value, mapping) : Task.FromResult(Option.None<TResult, TException>(option.Exception));

            static async Task<Option<TResult, TException>> Core(T value, Func<T, Task<Option<TResult, TException>>> mapping)
            {
                var resultOptionTask = TaskGuard.NotNull(mapping(value), nameof(mapping));
                return await resultOptionTask.ConfigureAwait(continueOnCapturedContext: false);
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
        /// <param name="executeOnCapturedContext">Whether to continue on the captured synchronization context after awaiting <paramref name="optionTask"/>. Defaults to false.</param>
        /// <returns>A task producing the resulting optional.</returns>
        public static Task<Option<TResult, TException>> FlatMapAsync<T, TException, TResult>(this Task<Option<T, TException>> optionTask, Func<T, Option<TResult, TException>> mapping, bool executeOnCapturedContext = false)
        {
            ArgumentNullException.ThrowIfNull(optionTask);
            ArgumentNullException.ThrowIfNull(mapping);
            return Core(optionTask, mapping, executeOnCapturedContext);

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
            return Core(optionTask, mapping, executeOnCapturedContext);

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
            return option.HasValue ? Core(option.Value, mapping, exceptionFactory) : Task.FromResult(Option.None<TResult, TException>(option.Exception));

            static async Task<Option<TResult, TException>> Core(T value, Func<T, Task<Option<TResult>>> mapping, Func<TException> exceptionFactory)
            {
                var resultOptionTask = TaskGuard.NotNull(mapping(value), nameof(mapping));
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
            return Core(optionTask, mapping, exceptionFactory, executeOnCapturedContext);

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
            return Core(optionTask, mapping, exceptionFactory, executeOnCapturedContext);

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
            return option.HasValue ? Core(option, predicate, exceptionFactory) : Task.FromResult(option);

            static async Task<Option<T, TException>> Core(Option<T, TException> option, Func<T, Task<bool>> predicate, Func<TException> exceptionFactory)
            {
                var predicateTask = TaskGuard.NotNull(predicate(option.Value), nameof(predicate));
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
            return Core(optionTask, predicate, exceptionFactory, executeOnCapturedContext);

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
            return Core(optionTask, predicate, exceptionFactory, executeOnCapturedContext);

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
            return option.HasValue ? Task.FromResult(option) : Core(alternativeFactory);

            static async Task<Option<T, TException>> Core(Func<Task<T>> alternativeFactory)
            {
                var alternativeTask = TaskGuard.NotNull(alternativeFactory(), nameof(alternativeFactory));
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
            return Core(optionTask, alternativeFactory, executeOnCapturedContext);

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
            return Core(optionTask, alternativeFactory, executeOnCapturedContext);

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
            return option.HasValue ? Task.FromResult(option) : Core(alternativeOptionFactory);

            static async Task<Option<T, TException>> Core(Func<Task<Option<T, TException>>> alternativeOptionFactory)
            {
                var alternativeOptionTask = TaskGuard.NotNull(alternativeOptionFactory(), nameof(alternativeOptionFactory));
                return await alternativeOptionTask.ConfigureAwait(continueOnCapturedContext: false);
            }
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
            return Core(optionTask, alternativeOptionFactory, executeOnCapturedContext);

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
            return Core(optionTask, alternativeOptionFactory, executeOnCapturedContext);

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
            return Core(optionTask);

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
            return Core(optionTask);

            static async Task<Option<T, TException>> Core(Task<Option<Option<T, TException>, TException>> optionTask)
            {
                var option = await optionTask.ConfigureAwait(continueOnCapturedContext: false);
                return option.Flatten();
            }
        }
    }
}
