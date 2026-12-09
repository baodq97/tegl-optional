using System.Linq;
using Tegl.Optional.Async;

namespace Tegl.Optional.Collections
{
    public static partial class OptionCollectionExtensions
    {
        // Sequence / Traverse: many options into one. The first empty or exceptional option wins and the rest of the
        // source is not enumerated (like Rust's collect::<Result<Vec<_>, _>>()). The values come back as an
        // IReadOnlyList<T>: an exact-size array for arrays and lists, a presized list otherwise; it is a fresh copy
        // (an empty source shares Array.Empty). Arrays and lists are read as spans (see TryGetSpan): a selector that
        // modifies the source list is not detected.

        /// <summary>
        /// Combines a sequence of optionals into one optional containing all the values, or an empty optional if any of them is empty.
        /// Enumeration stops at the first empty optional.
        /// </summary>
        /// <typeparam name="T">The type of the values.</typeparam>
        /// <param name="source">The optionals.</param>
        /// <returns>An optional containing the values in order, or an empty optional.</returns>
        public static Option<IReadOnlyList<T>> Sequence<T>(this IEnumerable<Option<T>> source) =>
            source.Traverse(static option => option);

        /// <summary>
        /// Combines a sequence of optionals into one optional containing all the values, or the first exceptional value.
        /// Enumeration stops at the first optional without a value.
        /// </summary>
        /// <typeparam name="T">The type of the values.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <param name="source">The optionals.</param>
        /// <returns>An optional containing the values in order, or the first exceptional value.</returns>
        public static Option<IReadOnlyList<T>, TException> Sequence<T, TException>(this IEnumerable<Option<T, TException>> source) =>
            source.Traverse(static option => option);

        /// <summary>
        /// Maps each element to an optional and combines the results into one optional containing all the values,
        /// or an empty optional if any of them is empty. Stops at the first empty result.
        /// </summary>
        /// <typeparam name="TSource">The type of the elements.</typeparam>
        /// <typeparam name="TResult">The type of the values.</typeparam>
        /// <param name="source">The elements.</param>
        /// <param name="selector">The function mapping an element to an optional.</param>
        /// <returns>An optional containing the values in order, or an empty optional.</returns>
        public static Option<IReadOnlyList<TResult>> Traverse<TSource, TResult>(this IEnumerable<TSource> source, Func<TSource, Option<TResult>> selector)
        {
            ArgumentNullException.ThrowIfNull(source);
            ArgumentNullException.ThrowIfNull(selector);

            if (TryGetSpan(source, out var span))
            {
                if (span.IsEmpty) return Option.Some<IReadOnlyList<TResult>>(Array.Empty<TResult>());
                var values = new TResult[span.Length];
                for (var i = 0; i < span.Length; i++)
                {
                    if (!selector(span[i]).TryGetValue(out var value)) return Option.None<IReadOnlyList<TResult>>();
                    values[i] = value;
                }

                return Option.Some<IReadOnlyList<TResult>>(values);
            }

            var list = NewList<TSource, TResult>(source);
            foreach (var element in source)
            {
                if (!selector(element).TryGetValue(out var value)) return Option.None<IReadOnlyList<TResult>>();
                list.Add(value);
            }

            return Option.Some<IReadOnlyList<TResult>>(list);
        }

        /// <summary>
        /// Maps each element to an optional and combines the results into one optional containing all the values,
        /// or the first exceptional value. Stops at the first result without a value.
        /// </summary>
        /// <typeparam name="TSource">The type of the elements.</typeparam>
        /// <typeparam name="TResult">The type of the values.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <param name="source">The elements.</param>
        /// <param name="selector">The function mapping an element to an optional.</param>
        /// <returns>An optional containing the values in order, or the first exceptional value.</returns>
        public static Option<IReadOnlyList<TResult>, TException> Traverse<TSource, TResult, TException>(this IEnumerable<TSource> source, Func<TSource, Option<TResult, TException>> selector)
        {
            ArgumentNullException.ThrowIfNull(source);
            ArgumentNullException.ThrowIfNull(selector);

            if (TryGetSpan(source, out var span))
            {
                if (span.IsEmpty) return Option.Some<IReadOnlyList<TResult>, TException>(Array.Empty<TResult>());
                var values = new TResult[span.Length];
                for (var i = 0; i < span.Length; i++)
                {
                    var option = selector(span[i]);
                    if (option.TryGetException(out var exception)) return Option.None<IReadOnlyList<TResult>, TException>(exception);
                    option.TryGetValue(out values[i]!);
                }

                return Option.Some<IReadOnlyList<TResult>, TException>(values);
            }

            var list = NewList<TSource, TResult>(source);
            foreach (var element in source)
            {
                var option = selector(element);
                if (option.TryGetException(out var exception)) return Option.None<IReadOnlyList<TResult>, TException>(exception);
                option.TryGetValue(out var value);
                list.Add(value!);
            }

            return Option.Some<IReadOnlyList<TResult>, TException>(list);
        }

        /// <summary>
        /// Maps each element to an optional asynchronously, one element at a time, and combines the results into one
        /// optional containing all the values, or an empty optional if any of them is empty. The selector is not called
        /// for the elements after the first empty result.
        /// </summary>
        /// <typeparam name="TSource">The type of the elements.</typeparam>
        /// <typeparam name="TResult">The type of the values.</typeparam>
        /// <param name="source">The elements.</param>
        /// <param name="selector">The asynchronous function mapping an element to an optional.</param>
        /// <returns>A task producing an optional containing the values in order, or an empty optional.</returns>
        public static Task<Option<IReadOnlyList<TResult>>> TraverseAsync<TSource, TResult>(this IEnumerable<TSource> source, Func<TSource, Task<Option<TResult>>> selector)
        {
            ArgumentNullException.ThrowIfNull(source);
            ArgumentNullException.ThrowIfNull(selector);
            return Core(source, selector);

            static async Task<Option<IReadOnlyList<TResult>>> Core(IEnumerable<TSource> source, Func<TSource, Task<Option<TResult>>> selector)
            {
                var list = NewList<TSource, TResult>(source);
                foreach (var element in source)
                {
                    var option = await TaskGuard.NotNull(selector(element), nameof(selector)).ConfigureAwait(false);
                    if (!option.TryGetValue(out var value)) return Option.None<IReadOnlyList<TResult>>();
                    list.Add(value);
                }

                return Option.Some<IReadOnlyList<TResult>>(list);
            }
        }

        /// <summary>
        /// Maps each element to an optional asynchronously, one element at a time, and combines the results into one
        /// optional containing all the values, or the first exceptional value. The selector is not called for the
        /// elements after the first result without a value.
        /// </summary>
        /// <typeparam name="TSource">The type of the elements.</typeparam>
        /// <typeparam name="TResult">The type of the values.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <param name="source">The elements.</param>
        /// <param name="selector">The asynchronous function mapping an element to an optional.</param>
        /// <returns>A task producing an optional containing the values in order, or the first exceptional value.</returns>
        public static Task<Option<IReadOnlyList<TResult>, TException>> TraverseAsync<TSource, TResult, TException>(this IEnumerable<TSource> source, Func<TSource, Task<Option<TResult, TException>>> selector)
        {
            ArgumentNullException.ThrowIfNull(source);
            ArgumentNullException.ThrowIfNull(selector);
            return Core(source, selector);

            static async Task<Option<IReadOnlyList<TResult>, TException>> Core(IEnumerable<TSource> source, Func<TSource, Task<Option<TResult, TException>>> selector)
            {
                var list = NewList<TSource, TResult>(source);
                foreach (var element in source)
                {
                    var option = await TaskGuard.NotNull(selector(element), nameof(selector)).ConfigureAwait(false);
                    if (option.TryGetException(out var exception)) return Option.None<IReadOnlyList<TResult>, TException>(exception);
                    option.TryGetValue(out var value);
                    list.Add(value!);
                }

                return Option.Some<IReadOnlyList<TResult>, TException>(list);
            }
        }

        private static List<TResult> NewList<TSource, TResult>(IEnumerable<TSource> source) =>
            source.TryGetNonEnumeratedCount(out var count) ? new List<TResult>(count) : new List<TResult>();
    }
}
