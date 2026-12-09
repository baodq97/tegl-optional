namespace Tegl.Optional.Collections
{
    public static partial class OptionCollectionExtensions
    {
        /// <summary>
        /// Splits a sequence of optionals into their values and their exceptional values, keeping the order of each.
        /// The source is enumerated once; arrays and lists are counted first, so both results are exact-size arrays.
        /// </summary>
        /// <remarks>
        /// The results are new collections (an empty side is <see cref="Array.Empty{T}"/>); the source is read eagerly.
        /// </remarks>
        /// <typeparam name="T">The type of the values.</typeparam>
        /// <typeparam name="TException">The type of the exceptional values.</typeparam>
        /// <param name="source">The optionals.</param>
        /// <returns>The values and the exceptional values, each in source order.</returns>
        /// <example>
        /// <code>
        /// var (valid, errors) = rows.Select(Validate).Partition();
        /// </code>
        /// </example>
        public static (IReadOnlyList<T> Values, IReadOnlyList<TException> Exceptions) Partition<T, TException>(this IEnumerable<Option<T, TException>> source)
        {
            ArgumentNullException.ThrowIfNull(source);

            if (TryGetSpan(source, out var span))
            {
                var valueCount = 0;
                foreach (var option in span)
                {
                    if (option.HasValue) valueCount++;
                }

                var values = valueCount == 0 ? Array.Empty<T>() : new T[valueCount];
                var exceptions = valueCount == span.Length ? Array.Empty<TException>() : new TException[span.Length - valueCount];
                int v = 0, e = 0;
                foreach (var option in span)
                {
                    if (option.HasValue) values[v++] = option.Value;
                    else exceptions[e++] = option.Exception;
                }

                return (values, exceptions);
            }

            var valueList = new List<T>();
            var exceptionList = new List<TException>();
            foreach (var option in source)
            {
                if (option.HasValue) valueList.Add(option.Value);
                else exceptionList.Add(option.Exception);
            }

            return (
                valueList.Count == 0 ? Array.Empty<T>() : valueList,
                exceptionList.Count == 0 ? Array.Empty<TException>() : exceptionList);
        }
    }
}
