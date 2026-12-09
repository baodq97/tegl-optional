// Note: Several of the below implementations are closely inspired by the corefx source code for FirstOrDefault, etc.

using System.Runtime.InteropServices;

namespace Tegl.Optional.Collections
{
    /// <summary>
    /// Extension methods for working with optionals in collections and dictionaries.
    /// </summary>
    public static partial class OptionCollectionExtensions
    {
        // Arrays and lists are scanned as spans, without an enumerator, like the BCL's TryGetSpan in
        // FirstOrDefault(predicate) and SingleOrDefault(predicate). As there, a predicate that modifies the list
        // is not detected.
        private static bool TryGetSpan<TSource>(IEnumerable<TSource> source, out ReadOnlySpan<TSource> span)
        {
            switch (source)
            {
                case TSource[] array:
                    span = array;
                    return true;
                case List<TSource> list:
                    span = CollectionsMarshal.AsSpan(list);
                    return true;
                default:
                    span = default;
                    return false;
            }
        }

        // The index of the first element matching the predicate, or -1.
        private static int IndexOf<TSource>(ReadOnlySpan<TSource> span, Func<TSource, bool> predicate)
        {
            for (var i = 0; i < span.Length; i++)
            {
                if (predicate(span[i]))
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>
        /// Flattens a sequence of optionals into a sequence containing all inner values.
        /// Empty elements are discarded.
        /// </summary>
        /// <param name="source">The sequence of optionals.</param>
        /// <returns>A flattened sequence of values.</returns>
        public static IEnumerable<T> Values<T>(this IEnumerable<Option<T>> source)
        {
            ArgumentNullException.ThrowIfNull(source);

            foreach (var option in source)
            {
                if (option.HasValue)
                {
                    yield return option.Value;
                }
            }
        }

        /// <summary>
        /// Flattens a sequence of optionals into a sequence containing all inner values.
        /// Empty elements and their exceptional values are discarded.
        /// </summary>
        /// <param name="source">The sequence of optionals.</param>
        /// <returns>A flattened sequence of values.</returns>
        public static IEnumerable<T> Values<T, TException>(this IEnumerable<Option<T, TException>> source)
        {
            ArgumentNullException.ThrowIfNull(source);

            foreach (var option in source)
            {
                if (option.HasValue)
                {
                    yield return option.Value;
                }
            }
        }

        /// <summary>
        /// Flattens a sequence of optionals into a sequence containing all exceptional values.
        /// Non-empty elements and their values are discarded.
        /// </summary>
        /// <param name="source">The sequence of optionals.</param>
        /// <returns>A flattened sequence of exceptional values.</returns>
        public static IEnumerable<TException> Exceptions<T, TException>(this IEnumerable<Option<T, TException>> source)
        {
            ArgumentNullException.ThrowIfNull(source);

            foreach (var option in source)
            {
                if (!option.HasValue)
                {
                    yield return option.Exception;
                }
            }
        }

        /// <summary>
        /// Returns the value associated with the specified key if such exists.
        /// A dictionary lookup will be used if available, otherwise falling
        /// back to a linear scan of the enumerable.
        /// </summary>
        /// <param name="source">The dictionary or enumerable in which to locate the key.</param>
        /// <param name="key">The key to locate.</param>
        /// <returns>An Option&lt;TValue&gt; instance containing the associated value if located.</returns>
        public static Option<TValue> GetValueOrNone<TKey, TValue>(this IEnumerable<KeyValuePair<TKey, TValue>> source, TKey key)
        {
            ArgumentNullException.ThrowIfNull(source);

            if (source is IDictionary<TKey, TValue> dictionary)
            {
                return dictionary.TryGetValue(key, out var value) ? Option.Some(value) : Option.None<TValue>();
            }
            else if (source is IReadOnlyDictionary<TKey, TValue> readOnlyDictionary)
            {
                return readOnlyDictionary.TryGetValue(key, out var value) ? Option.Some(value) : Option.None<TValue>();
            }

            foreach (var pair in source)
            {
                if (EqualityComparer<TKey>.Default.Equals(pair.Key, key))
                {
                    return Option.Some(pair.Value);
                }
            }

            return Option.None<TValue>();
        }

        /// <summary>
        /// Returns the first element of a sequence if such exists.
        /// </summary>
        /// <param name="source">The sequence to return the first element from.</param>
        /// <returns>An Option&lt;T&gt; instance containing the first element if present.</returns>
        public static Option<TSource> FirstOrNone<TSource>(this IEnumerable<TSource> source)
        {
            ArgumentNullException.ThrowIfNull(source);

            if (source is IList<TSource> list)
            {
                if (list.Count > 0)
                {
                    return list[0].Some();
                }
            }
            else if (source is IReadOnlyList<TSource> readOnlyList)
            {
                if (readOnlyList.Count > 0)
                {
                    return readOnlyList[0].Some();
                }
            }
            else
            {
                using (var enumerator = source.GetEnumerator())
                {
                    if (enumerator.MoveNext())
                    {
                        return enumerator.Current.Some();
                    }
                }
            }

            return Option.None<TSource>();
        }

        /// <summary>
        /// Returns the first element of a sequence, satisfying a specified predicate, 
        /// if such exists.
        /// </summary>
        /// <param name="source">The sequence to return the first element from.</param>
        /// <param name="predicate">The predicate to filter by.</param>
        /// <returns>An Option&lt;T&gt; instance containing the first element if present.</returns>
        public static Option<TSource> FirstOrNone<TSource>(this IEnumerable<TSource> source, Func<TSource, bool> predicate)
        {
            ArgumentNullException.ThrowIfNull(source);
            ArgumentNullException.ThrowIfNull(predicate);

            if (TryGetSpan(source, out var span))
            {
                // An inline loop, not IndexOf: through that helper the FirstOrNone benchmark ran 2.2x slower (16 vs 7.2 us).
                foreach (var element in span)
                {
                    if (predicate(element))
                    {
                        return element.Some();
                    }
                }

                return Option.None<TSource>();
            }

            foreach (var element in source)
            {
                if (predicate(element))
                {
                    return element.Some();
                }
            }

            return Option.None<TSource>();
        }

        /// <summary>
        /// Returns the last element of a sequence if such exists.
        /// </summary>
        /// <param name="source">The sequence to return the last element from.</param>
        /// <returns>An Option&lt;T&gt; instance containing the last element if present.</returns>
        public static Option<TSource> LastOrNone<TSource>(this IEnumerable<TSource> source)
        {
            ArgumentNullException.ThrowIfNull(source);

            if (source is IList<TSource> list)
            {
                var count = list.Count;
                if (count > 0)
                {
                    return list[count - 1].Some();
                }
            }
            else if (source is IReadOnlyList<TSource> readOnlyList)
            {
                var count = readOnlyList.Count;
                if (count > 0)
                {
                    return readOnlyList[count - 1].Some();
                }
            }
            else
            {
                using (var enumerator = source.GetEnumerator())
                {
                    if (enumerator.MoveNext())
                    {
                        TSource result;
                        do
                        {
                            result = enumerator.Current;
                        }
                        while (enumerator.MoveNext());

                        return result.Some();
                    }
                }
            }

            return Option.None<TSource>();
        }

        /// <summary>
        /// Returns the last element of a sequence, satisfying a specified predicate, 
        /// if such exists.
        /// </summary>
        /// <param name="source">The sequence to return the last element from.</param>
        /// <param name="predicate">The predicate to filter by.</param>
        /// <returns>An Option&lt;T&gt; instance containing the last element if present.</returns>
        public static Option<TSource> LastOrNone<TSource>(this IEnumerable<TSource> source, Func<TSource, bool> predicate)
        {
            ArgumentNullException.ThrowIfNull(source);
            ArgumentNullException.ThrowIfNull(predicate);

            if (source is IList<TSource> list)
            {
                for (var i = list.Count - 1; i >= 0; --i)
                {
                    var result = list[i];
                    if (predicate(result))
                    {
                        return result.Some();
                    }
                }
            }
            else if (source is IReadOnlyList<TSource> readOnlyList)
            {
                for (var i = readOnlyList.Count - 1; i >= 0; --i)
                {
                    var result = readOnlyList[i];
                    if (predicate(result))
                    {
                        return result.Some();
                    }
                }
            }
            else
            {
                using (var enumerator = source.GetEnumerator())
                {
                    while (enumerator.MoveNext())
                    {
                        var result = enumerator.Current;
                        if (predicate(result))
                        {
                            while (enumerator.MoveNext())
                            {
                                var element = enumerator.Current;
                                if (predicate(element))
                                {
                                    result = element;
                                }
                            }

                            return result.Some();
                        }
                    }
                }
            }

            return Option.None<TSource>();
        }

        /// <summary>
        /// Returns a single element from a sequence, if it exists 
        /// and is the only element in the sequence.
        /// </summary>
        /// <param name="source">The sequence to return the element from.</param>
        /// <returns>An Option&lt;T&gt; instance containing the element if present.</returns>
        public static Option<TSource> SingleOrNone<TSource>(this IEnumerable<TSource> source)
        {
            ArgumentNullException.ThrowIfNull(source);

            if (source is IList<TSource> list)
            {
                switch (list.Count)
                {
                    case 0: return Option.None<TSource>();
                    case 1: return list[0].Some();
                }
            }
            else if (source is IReadOnlyList<TSource> readOnlyList)
            {
                switch (readOnlyList.Count)
                {
                    case 0: return Option.None<TSource>();
                    case 1: return readOnlyList[0].Some();
                }
            }
            else
            {
                using (var enumerator = source.GetEnumerator())
                {
                    if (!enumerator.MoveNext())
                    {
                        return Option.None<TSource>();
                    }

                    var result = enumerator.Current;
                    if (!enumerator.MoveNext())
                    {
                        return result.Some();
                    }
                }
            }

            return Option.None<TSource>();
        }

        /// <summary>
        /// Returns a single element from a sequence, satisfying a specified predicate, 
        /// if it exists and is the only element in the sequence.
        /// </summary>
        /// <param name="source">The sequence to return the element from.</param>
        /// <param name="predicate">The predicate to filter by.</param>
        /// <returns>An Option&lt;T&gt; instance containing the element if present.</returns>
        public static Option<TSource> SingleOrNone<TSource>(this IEnumerable<TSource> source, Func<TSource, bool> predicate)
        {
            ArgumentNullException.ThrowIfNull(source);
            ArgumentNullException.ThrowIfNull(predicate);

            if (TryGetSpan(source, out var span))
            {
                // One pass: find the first match, then make sure the rest holds no second one.
                var index = IndexOf(span, predicate);
                return index >= 0 && IndexOf(span[(index + 1)..], predicate) < 0
                    ? span[index].Some()
                    : Option.None<TSource>();
            }

            using (var enumerator = source.GetEnumerator())
            {
                while (enumerator.MoveNext())
                {
                    var result = enumerator.Current;
                    if (predicate(result))
                    {
                        while (enumerator.MoveNext())
                        {
                            if (predicate(enumerator.Current))
                            {
                                return Option.None<TSource>();
                            }
                        }

                        return result.Some();
                    }
                }
            }

            return Option.None<TSource>();
        }

        /// <summary>
        /// Returns an element at a specified position in a sequence if such exists.
        /// </summary>
        /// <param name="source">The sequence to return the element from.</param>
        /// <param name="index">The index in the sequence.</param>
        /// <returns>An Option&lt;T&gt; instance containing the element if found.</returns>
        public static Option<TSource> ElementAtOrNone<TSource>(this IEnumerable<TSource> source, int index)
        {
            ArgumentNullException.ThrowIfNull(source);

            if (index >= 0)
            {
                if (source is IList<TSource> list)
                {
                    if (index < list.Count)
                    {
                        return list[index].Some();
                    }
                }
                else if (source is IReadOnlyList<TSource> readOnlyList)
                {
                    if (index < readOnlyList.Count)
                    {
                        return readOnlyList[index].Some();
                    }
                }
                else
                {
                    using (var enumerator = source.GetEnumerator())
                    {
                        while (enumerator.MoveNext())
                        {
                            if (index == 0)
                            {
                                return enumerator.Current.Some();
                            }

                            index--;
                        }
                    }
                }
            }

            return Option.None<TSource>();
        }
    }
}
