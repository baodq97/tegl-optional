using System;

namespace Tegl.Optional.Linq
{
    /// <summary>
    /// LINQ query syntax support for optionals (<c>from</c>, <c>where</c>, <c>select</c>).
    /// </summary>
    public static class OptionLinqExtensions
    {
        /// <summary>
        /// Projects the value of the optional (LINQ <c>select</c>).
        /// </summary>
        /// <typeparam name="TSource">The type of the source value.</typeparam>
        /// <typeparam name="TResult">The type of the resulting value.</typeparam>
        /// <param name="source">The source optional.</param>
        /// <param name="selector">The projection applied to the value.</param>
        /// <returns>The resulting optional.</returns>
        public static Option<TResult> Select<TSource, TResult>(this Option<TSource> source, Func<TSource, TResult> selector)
        {
            ArgumentNullException.ThrowIfNull(selector);
            return source.Map(selector);
        }

        /// <summary>
        /// Binds the optional to another optional (LINQ <c>from ... from ...</c>).
        /// </summary>
        /// <typeparam name="TSource">The type of the source value.</typeparam>
        /// <typeparam name="TResult">The type of the resulting value.</typeparam>
        /// <param name="source">The source optional.</param>
        /// <param name="selector">The projection applied to the value.</param>
        /// <returns>The resulting optional.</returns>
        public static Option<TResult> SelectMany<TSource, TResult>(this Option<TSource> source, Func<TSource, Option<TResult>> selector)
        {
            ArgumentNullException.ThrowIfNull(selector);
            return source.FlatMap(selector);
        }

        /// <summary>
        /// Binds the optional to another optional (LINQ <c>from ... from ...</c>).
        /// </summary>
        /// <typeparam name="TSource">The type of the source value.</typeparam>
        /// <typeparam name="TCollection">The type of the intermediate value.</typeparam>
        /// <typeparam name="TResult">The type of the resulting value.</typeparam>
        /// <param name="source">The source optional.</param>
        /// <param name="collectionSelector">A function returning the optional to bind to.</param>
        /// <param name="resultSelector">A function combining both values into the result.</param>
        /// <returns>The resulting optional.</returns>
        public static Option<TResult> SelectMany<TSource, TCollection, TResult>(
                this Option<TSource> source,
                Func<TSource, Option<TCollection>> collectionSelector,
                Func<TSource, TCollection, TResult> resultSelector)
        {
            ArgumentNullException.ThrowIfNull(collectionSelector);
            ArgumentNullException.ThrowIfNull(resultSelector);
            if (!source.HasValue) return Option.None<TResult>();
            var collection = collectionSelector(source.Value);
            return collection.HasValue
                ? Option.Some(resultSelector(source.Value, collection.Value))
                : Option.None<TResult>();
        }

        /// <summary>
        /// Empties the optional if the value does not satisfy the predicate (LINQ <c>where</c>).
        /// </summary>
        /// <typeparam name="TSource">The type of the source value.</typeparam>
        /// <param name="source">The source optional.</param>
        /// <param name="predicate">The predicate the value must satisfy.</param>
        /// <returns>The resulting optional.</returns>
        public static Option<TSource> Where<TSource>(this Option<TSource> source, Func<TSource, bool> predicate)
        {
            ArgumentNullException.ThrowIfNull(predicate);
            return source.Filter(predicate);
        }

        /// <summary>
        /// Projects the value of the optional (LINQ <c>select</c>).
        /// </summary>
        /// <typeparam name="TSource">The type of the source value.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <typeparam name="TResult">The type of the resulting value.</typeparam>
        /// <param name="source">The source optional.</param>
        /// <param name="selector">The projection applied to the value.</param>
        /// <returns>The resulting optional.</returns>
        public static Option<TResult, TException> Select<TSource, TException, TResult>(this Option<TSource, TException> source, Func<TSource, TResult> selector)
        {
            ArgumentNullException.ThrowIfNull(selector);
            return source.Map(selector);
        }

        /// <summary>
        /// Binds the optional to another optional (LINQ <c>from ... from ...</c>).
        /// </summary>
        /// <typeparam name="TSource">The type of the source value.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <typeparam name="TResult">The type of the resulting value.</typeparam>
        /// <param name="source">The source optional.</param>
        /// <param name="selector">The projection applied to the value.</param>
        /// <returns>The resulting optional.</returns>
        public static Option<TResult, TException> SelectMany<TSource, TException, TResult>(
                this Option<TSource, TException> source,
                Func<TSource, Option<TResult, TException>> selector)
        {
            ArgumentNullException.ThrowIfNull(selector);
            return source.FlatMap(selector);
        }

        /// <summary>
        /// Binds the optional to another optional (LINQ <c>from ... from ...</c>).
        /// </summary>
        /// <typeparam name="TSource">The type of the source value.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <typeparam name="TCollection">The type of the intermediate value.</typeparam>
        /// <typeparam name="TResult">The type of the resulting value.</typeparam>
        /// <param name="source">The source optional.</param>
        /// <param name="collectionSelector">A function returning the optional to bind to.</param>
        /// <param name="resultSelector">A function combining both values into the result.</param>
        /// <returns>The resulting optional.</returns>
        public static Option<TResult, TException> SelectMany<TSource, TException, TCollection, TResult>(
                this Option<TSource, TException> source,
                Func<TSource, Option<TCollection, TException>> collectionSelector,
                Func<TSource, TCollection, TResult> resultSelector)
        {
            ArgumentNullException.ThrowIfNull(collectionSelector);
            ArgumentNullException.ThrowIfNull(resultSelector);
            if (!source.HasValue) return Option.None<TResult, TException>(source.Exception);
            var collection = collectionSelector(source.Value);
            return collection.HasValue
                ? Option.Some<TResult, TException>(resultSelector(source.Value, collection.Value))
                : Option.None<TResult, TException>(collection.Exception);
        }
    }
}
