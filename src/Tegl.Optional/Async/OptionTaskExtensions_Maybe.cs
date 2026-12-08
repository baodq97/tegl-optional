using System;
using System.Diagnostics.CodeAnalysis;
using System.Threading.Tasks;

namespace Tegl.Optional.Async
{
    /// <summary>
    /// Asynchronous combinators for <see cref="Option{T}"/> and <see cref="Option{T, TException}"/>, on optionals and on tasks producing optionals.
    /// </summary>
    [SuppressMessage("ApiDesign", "RS0026:Do not add multiple public overloads with optional parameters", Justification = "Upstream design: every Task-receiver overload ends with the same optional `bool executeOnCapturedContext = false`, so overloads differ only in their required parameters.")]
    [SuppressMessage("ApiDesign", "RS0027:API with optional parameter(s) should have the most parameters amongst its public overloads", Justification = "See RS0026: the optional parameter is the same trailing flag on every Task-receiver overload.")]
    public static partial class OptionTaskExtensions
    {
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

            return option.Map(mapping).Match(
                some: async valueTask =>
                {
                    if (valueTask == null) throw new InvalidOperationException($"{nameof(mapping)} must not return a null task.");
                    var value = await valueTask.ConfigureAwait(continueOnCapturedContext: false);
                    return value.Some();
                },
                none: () => Task.FromResult(Option.None<TResult>())
            );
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
        public static async Task<Option<TResult>> MapAsync<T, TResult>(this Task<Option<T>> optionTask, Func<T, TResult> mapping, bool executeOnCapturedContext = false)
        {
            ArgumentNullException.ThrowIfNull(optionTask);
            ArgumentNullException.ThrowIfNull(mapping);

            var option = await optionTask.ConfigureAwait(executeOnCapturedContext);
            return option.Map(mapping);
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
        public static async Task<Option<TResult>> MapAsync<T, TResult>(this Task<Option<T>> optionTask, Func<T, Task<TResult>> mapping, bool executeOnCapturedContext = false)
        {
            ArgumentNullException.ThrowIfNull(optionTask);
            ArgumentNullException.ThrowIfNull(mapping);

            var option = await optionTask.ConfigureAwait(executeOnCapturedContext);
            return await option.MapAsync(mapping).ConfigureAwait(continueOnCapturedContext: false);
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

            return option.Map(mapping).Match(
                some: resultOptionTask =>
                {
                    if (resultOptionTask == null) throw new InvalidOperationException($"{nameof(mapping)} must not return a null task.");
                    return resultOptionTask;
                },
                none: () => Task.FromResult(Option.None<TResult>())
            );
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
        public static async Task<Option<TResult>> FlatMapAsync<T, TResult>(this Task<Option<T>> optionTask, Func<T, Option<TResult>> mapping, bool executeOnCapturedContext = false)
        {
            ArgumentNullException.ThrowIfNull(optionTask);
            ArgumentNullException.ThrowIfNull(mapping);

            var option = await optionTask.ConfigureAwait(executeOnCapturedContext);
            return option.FlatMap(mapping);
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
        public static async Task<Option<TResult>> FlatMapAsync<T, TResult>(this Task<Option<T>> optionTask, Func<T, Task<Option<TResult>>> mapping, bool executeOnCapturedContext = false)
        {
            ArgumentNullException.ThrowIfNull(optionTask);
            ArgumentNullException.ThrowIfNull(mapping);

            var option = await optionTask.ConfigureAwait(executeOnCapturedContext);
            return await option.FlatMapAsync(mapping).ConfigureAwait(continueOnCapturedContext: false);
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

            return option.FlatMapAsync(async value =>
            {
                var resultOptionTask = mapping(value) ?? throw new InvalidOperationException($"{nameof(mapping)} must not return a null task.");
                var resultOption = await (resultOptionTask).ConfigureAwait(false);
                return resultOption.WithoutException();
            });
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
        public static async Task<Option<TResult>> FlatMapAsync<T, TResult, TException>(this Task<Option<T>> optionTask, Func<T, Option<TResult, TException>> mapping, bool executeOnCapturedContext = false)
        {
            ArgumentNullException.ThrowIfNull(optionTask);
            ArgumentNullException.ThrowIfNull(mapping);

            var option = await optionTask.ConfigureAwait(executeOnCapturedContext);
            return option.FlatMap(mapping);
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
        public static async Task<Option<TResult>> FlatMapAsync<T, TResult, TException>(this Task<Option<T>> optionTask, Func<T, Task<Option<TResult, TException>>> mapping, bool executeOnCapturedContext = false)
        {
            ArgumentNullException.ThrowIfNull(optionTask);
            ArgumentNullException.ThrowIfNull(mapping);

            var option = await optionTask.ConfigureAwait(executeOnCapturedContext);
            return await option.FlatMapAsync(mapping).ConfigureAwait(continueOnCapturedContext: false);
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

            return option.Match(
                some: async value =>
                {
                    var predicateTask = predicate(value);
                    if (predicateTask == null) throw new InvalidOperationException($"{nameof(predicate)} must not return a null task.");

                    var condition = await predicateTask.ConfigureAwait(continueOnCapturedContext: false);
                    return option.Filter(condition);
                },
                none: () => Task.FromResult(option)
            );
        }

        /// <summary>
        /// Awaits the optional, then empties the optional if the value is present but does not satisfy a predicate.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="optionTask">A task producing the optional.</param>
        /// <param name="predicate">The predicate the value must satisfy.</param>
        /// <param name="executeOnCapturedContext">Whether to continue on the captured synchronization context after awaiting <paramref name="optionTask"/>. Defaults to false.</param>
        /// <returns>A task producing the resulting optional.</returns>
        public static async Task<Option<T>> FilterAsync<T>(this Task<Option<T>> optionTask, Func<T, bool> predicate, bool executeOnCapturedContext = false)
        {
            ArgumentNullException.ThrowIfNull(optionTask);
            ArgumentNullException.ThrowIfNull(predicate);

            var option = await optionTask.ConfigureAwait(executeOnCapturedContext);
            return option.Filter(predicate);
        }

        /// <summary>
        /// Awaits the optional, then empties the optional if the value is present but does not satisfy an asynchronous predicate.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="optionTask">A task producing the optional.</param>
        /// <param name="predicate">The predicate the value must satisfy.</param>
        /// <param name="executeOnCapturedContext">Whether to continue on the captured synchronization context after awaiting <paramref name="optionTask"/>. Defaults to false.</param>
        /// <returns>A task producing the resulting optional.</returns>
        public static async Task<Option<T>> FilterAsync<T>(this Task<Option<T>> optionTask, Func<T, Task<bool>> predicate, bool executeOnCapturedContext = false)
        {
            ArgumentNullException.ThrowIfNull(optionTask);
            ArgumentNullException.ThrowIfNull(predicate);

            var option = await optionTask.ConfigureAwait(executeOnCapturedContext);
            return await option.FilterAsync(predicate).ConfigureAwait(continueOnCapturedContext: false);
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
        public static async Task<Option<T>> OrAsync<T>(this Option<T> option, Func<Task<T>> alternativeFactory)
        {
            ArgumentNullException.ThrowIfNull(alternativeFactory);

            if (option.HasValue) return option;

            var alternativeTask = alternativeFactory();
            if (alternativeTask == null) throw new InvalidOperationException($"{nameof(alternativeFactory)} must not return a null task.");

            var alternative = await alternativeTask.ConfigureAwait(continueOnCapturedContext: false);
            return alternative.Some();
        }

        /// <summary>
        /// Awaits the optional, then returns the optional if it has a value; otherwise returns an optional containing the alternative value created by a function.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="optionTask">A task producing the optional.</param>
        /// <param name="alternativeFactory">A function creating the alternative value.</param>
        /// <param name="executeOnCapturedContext">Whether to continue on the captured synchronization context after awaiting <paramref name="optionTask"/>. Defaults to false.</param>
        /// <returns>A task producing the resulting optional.</returns>
        public static async Task<Option<T>> OrAsync<T>(this Task<Option<T>> optionTask, Func<T> alternativeFactory, bool executeOnCapturedContext = false)
        {
            ArgumentNullException.ThrowIfNull(optionTask);
            ArgumentNullException.ThrowIfNull(alternativeFactory);

            var option = await optionTask.ConfigureAwait(executeOnCapturedContext);
            return option.Or(alternativeFactory);
        }

        /// <summary>
        /// Awaits the optional, then returns the optional if it has a value; otherwise returns an optional containing the alternative value created by an asynchronous function.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="optionTask">A task producing the optional.</param>
        /// <param name="alternativeFactory">A function creating the alternative value.</param>
        /// <param name="executeOnCapturedContext">Whether to continue on the captured synchronization context after awaiting <paramref name="optionTask"/>. Defaults to false.</param>
        /// <returns>A task producing the resulting optional.</returns>
        public static async Task<Option<T>> OrAsync<T>(this Task<Option<T>> optionTask, Func<Task<T>> alternativeFactory, bool executeOnCapturedContext = false)
        {
            ArgumentNullException.ThrowIfNull(optionTask);
            ArgumentNullException.ThrowIfNull(alternativeFactory);

            var option = await optionTask.ConfigureAwait(executeOnCapturedContext);
            return await option.OrAsync(alternativeFactory).ConfigureAwait(continueOnCapturedContext: false);
        }

        /// <summary>
        /// Returns the optional if it has a value; otherwise returns the alternative optional created by an asynchronous function.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="option">The optional.</param>
        /// <param name="alternativeOptionFactory">A function creating the alternative optional.</param>
        /// <returns>A task producing the resulting optional.</returns>
        public static async Task<Option<T>> ElseAsync<T>(this Option<T> option, Func<Task<Option<T>>> alternativeOptionFactory)
        {
            ArgumentNullException.ThrowIfNull(alternativeOptionFactory);

            if (option.HasValue) return option;

            var alternativeOptionTask = alternativeOptionFactory();
            if (alternativeOptionTask == null) throw new InvalidOperationException($"{nameof(alternativeOptionFactory)} must not return a null task.");

            return await alternativeOptionTask.ConfigureAwait(continueOnCapturedContext: false);
        }

        /// <summary>
        /// Awaits the optional, then returns the optional if it has a value; otherwise returns the alternative optional created by a function.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="optionTask">A task producing the optional.</param>
        /// <param name="alternativeOptionFactory">A function creating the alternative optional.</param>
        /// <param name="executeOnCapturedContext">Whether to continue on the captured synchronization context after awaiting <paramref name="optionTask"/>. Defaults to false.</param>
        /// <returns>A task producing the resulting optional.</returns>
        public static async Task<Option<T>> ElseAsync<T>(this Task<Option<T>> optionTask, Func<Option<T>> alternativeOptionFactory, bool executeOnCapturedContext = false)
        {
            ArgumentNullException.ThrowIfNull(optionTask);
            ArgumentNullException.ThrowIfNull(alternativeOptionFactory);

            var option = await optionTask.ConfigureAwait(executeOnCapturedContext);
            return option.Else(alternativeOptionFactory);
        }

        /// <summary>
        /// Awaits the optional, then returns the optional if it has a value; otherwise returns the alternative optional created by an asynchronous function.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="optionTask">A task producing the optional.</param>
        /// <param name="alternativeOptionFactory">A function creating the alternative optional.</param>
        /// <param name="executeOnCapturedContext">Whether to continue on the captured synchronization context after awaiting <paramref name="optionTask"/>. Defaults to false.</param>
        /// <returns>A task producing the resulting optional.</returns>
        public static async Task<Option<T>> ElseAsync<T>(this Task<Option<T>> optionTask, Func<Task<Option<T>>> alternativeOptionFactory, bool executeOnCapturedContext = false)
        {
            ArgumentNullException.ThrowIfNull(optionTask);
            ArgumentNullException.ThrowIfNull(alternativeOptionFactory);

            var option = await optionTask.ConfigureAwait(executeOnCapturedContext);
            return await option.ElseAsync(alternativeOptionFactory).ConfigureAwait(continueOnCapturedContext: false);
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
        public static async Task<Option<T, TException>> WithExceptionAsync<T, TException>(this Task<Option<T>> optionTask, Func<TException> exceptionFactory, bool executeOnCapturedContext = false)
        {
            ArgumentNullException.ThrowIfNull(optionTask);
            ArgumentNullException.ThrowIfNull(exceptionFactory);

            var option = await optionTask.ConfigureAwait(executeOnCapturedContext);
            return option.WithException(exceptionFactory);
        }

        /// <summary>
        /// Awaits the optional, then flattens a nested optional.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="optionTask">A task producing the optional.</param>
        /// <returns>A task producing the resulting optional.</returns>
        public static async Task<Option<T>> FlattenAsync<T>(this Task<Option<Option<T>>> optionTask)
        {
            ArgumentNullException.ThrowIfNull(optionTask);

            var option = await optionTask.ConfigureAwait(continueOnCapturedContext: false);
            return option.Flatten();
        }
    }
}
