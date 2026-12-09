namespace Tegl.Optional.Async.Linq
{
    /// <summary>
    /// LINQ query syntax support for tasks producing optionals.
    /// </summary>
    /// <remarks>
    /// Errors follow the same contract as <see cref="OptionTaskExtensions"/>: a null argument throws from the call; an exception thrown by a
    /// selector or predicate, a selector returning a null task, and a faulted or canceled source are reported through the returned task.
    /// </remarks>
    public static class OptionTaskLinqExtensions
    {
        /// <summary>
        /// Awaits the optional, then projects the value of the optional (LINQ <c>select</c>).
        /// </summary>
        /// <typeparam name="TSource">The type of the source value.</typeparam>
        /// <typeparam name="TResult">The type of the resulting value.</typeparam>
        /// <param name="source">The source optional.</param>
        /// <param name="selector">The projection applied to the value.</param>
        /// <returns>A task producing the resulting optional.</returns>
        public static Task<Option<TResult>> Select<TSource, TResult>(this Task<Option<TSource>> source, Func<TSource, TResult> selector)
        {
            ArgumentNullException.ThrowIfNull(source);
            ArgumentNullException.ThrowIfNull(selector);
            return source.MapAsync(selector);
        }

        /// <summary>
        /// Awaits the optional, then binds the optional to another optional (LINQ <c>from ... from ...</c>).
        /// </summary>
        /// <typeparam name="TSource">The type of the source value.</typeparam>
        /// <typeparam name="TResult">The type of the resulting value.</typeparam>
        /// <param name="source">The source optional.</param>
        /// <param name="selector">The projection applied to the value.</param>
        /// <returns>A task producing the resulting optional.</returns>
        public static Task<Option<TResult>> SelectMany<TSource, TResult>(this Task<Option<TSource>> source, Func<TSource, Task<Option<TResult>>> selector)
        {
            ArgumentNullException.ThrowIfNull(source);
            ArgumentNullException.ThrowIfNull(selector);
            return source.FlatMapAsync(selector);
        }

        /// <summary>
        /// Awaits the optional, then binds the optional to another optional (LINQ <c>from ... from ...</c>).
        /// </summary>
        /// <typeparam name="TSource">The type of the source value.</typeparam>
        /// <typeparam name="TCollection">The type of the intermediate value.</typeparam>
        /// <typeparam name="TResult">The type of the resulting value.</typeparam>
        /// <param name="source">The source optional.</param>
        /// <param name="collectionSelector">A function returning the optional to bind to.</param>
        /// <param name="resultSelector">A function combining both values into the result.</param>
        /// <returns>A task producing the resulting optional.</returns>
        public static Task<Option<TResult>> SelectMany<TSource, TCollection, TResult>(
                this Task<Option<TSource>> source,
                Func<TSource, Task<Option<TCollection>>> collectionSelector,
                Func<TSource, TCollection, TResult> resultSelector)
        {
            ArgumentNullException.ThrowIfNull(source);
            ArgumentNullException.ThrowIfNull(collectionSelector);
            ArgumentNullException.ThrowIfNull(resultSelector);
            return source.FlatMapAsync(src => TaskGuard.NotNull(collectionSelector(src), nameof(collectionSelector)).MapAsync(elem => resultSelector(src, elem)));
        }

        /// <summary>
        /// Awaits the optional, then empties the optional if the value does not satisfy the predicate (LINQ <c>where</c>).
        /// </summary>
        /// <typeparam name="TSource">The type of the source value.</typeparam>
        /// <param name="source">The source optional.</param>
        /// <param name="predicate">The predicate the value must satisfy.</param>
        /// <returns>A task producing the resulting optional.</returns>
        public static Task<Option<TSource>> Where<TSource>(this Task<Option<TSource>> source, Func<TSource, bool> predicate)
        {
            ArgumentNullException.ThrowIfNull(source);
            ArgumentNullException.ThrowIfNull(predicate);
            return source.FilterAsync(predicate);
        }

        /// <summary>
        /// Awaits the optional, then projects the value of the optional (LINQ <c>select</c>).
        /// </summary>
        /// <typeparam name="TSource">The type of the source value.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <typeparam name="TResult">The type of the resulting value.</typeparam>
        /// <param name="source">The source optional.</param>
        /// <param name="selector">The projection applied to the value.</param>
        /// <returns>A task producing the resulting optional.</returns>
        public static Task<Option<TResult, TException>> Select<TSource, TException, TResult>(this Task<Option<TSource, TException>> source, Func<TSource, TResult> selector)
        {
            ArgumentNullException.ThrowIfNull(source);
            ArgumentNullException.ThrowIfNull(selector);
            return source.MapAsync(selector);
        }

        /// <summary>
        /// Awaits the optional, then binds the optional to another optional (LINQ <c>from ... from ...</c>).
        /// </summary>
        /// <typeparam name="TSource">The type of the source value.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <typeparam name="TResult">The type of the resulting value.</typeparam>
        /// <param name="source">The source optional.</param>
        /// <param name="selector">The projection applied to the value.</param>
        /// <returns>A task producing the resulting optional.</returns>
        public static Task<Option<TResult, TException>> SelectMany<TSource, TException, TResult>(
                this Task<Option<TSource, TException>> source,
                Func<TSource, Task<Option<TResult, TException>>> selector)
        {
            ArgumentNullException.ThrowIfNull(source);
            ArgumentNullException.ThrowIfNull(selector);
            return source.FlatMapAsync(selector);
        }

        /// <summary>
        /// Awaits the optional, then binds the optional to another optional (LINQ <c>from ... from ...</c>).
        /// </summary>
        /// <typeparam name="TSource">The type of the source value.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <typeparam name="TCollection">The type of the intermediate value.</typeparam>
        /// <typeparam name="TResult">The type of the resulting value.</typeparam>
        /// <param name="source">The source optional.</param>
        /// <param name="collectionSelector">A function returning the optional to bind to.</param>
        /// <param name="resultSelector">A function combining both values into the result.</param>
        /// <returns>A task producing the resulting optional.</returns>
        public static Task<Option<TResult, TException>> SelectMany<TSource, TException, TCollection, TResult>(
                this Task<Option<TSource, TException>> source,
                Func<TSource, Task<Option<TCollection, TException>>> collectionSelector,
                Func<TSource, TCollection, TResult> resultSelector)
        {
            ArgumentNullException.ThrowIfNull(source);
            ArgumentNullException.ThrowIfNull(collectionSelector);
            ArgumentNullException.ThrowIfNull(resultSelector);
            return source.FlatMapAsync(src => TaskGuard.NotNull(collectionSelector(src), nameof(collectionSelector)).MapAsync(elem => resultSelector(src, elem)));
        }
    }
}
