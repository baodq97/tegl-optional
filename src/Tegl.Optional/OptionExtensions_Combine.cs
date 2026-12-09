namespace Tegl.Optional
{
    public static partial class OptionExtensions
    {
        // Combine: independent options of different types into one, through a selector. The first exceptional value in
        // tuple order wins, and the selector runs only when every option has a value. Unlike query syntax, no closure is
        // built per step, so nothing is allocated beyond what the selector creates.

        /// <summary>
        /// Combines two independent optionals into one, using a selector on their values.
        /// </summary>
        /// <typeparam name="T1">The type of the first value.</typeparam>
        /// <typeparam name="T2">The type of the second value.</typeparam>
        /// <typeparam name="TResult">The type of the result.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <param name="options">The optionals.</param>
        /// <param name="selector">The function combining the values; it runs only if every optional has a value.</param>
        /// <returns>The selector's result, or the first exceptional value in tuple order.</returns>
        /// <example>
        /// <code>
        /// var user = (ParseName(form), ParseAge(form)).Combine((name, age) => new User(name, age));
        /// </code>
        /// </example>
        public static Option<TResult, TException> Combine<T1, T2, TResult, TException>(
            this (Option<T1, TException>, Option<T2, TException>) options,
            Func<T1, T2, TResult> selector)
        {
            ArgumentNullException.ThrowIfNull(selector);
            var (option1, option2) = options;
            if (!option1.HasValue) return Option.None<TResult, TException>(option1.Exception);
            if (!option2.HasValue) return Option.None<TResult, TException>(option2.Exception);
            return Option.Some<TResult, TException>(selector(option1.Value, option2.Value));
        }

        /// <summary>
        /// Combines three independent optionals into one, using a selector on their values.
        /// </summary>
        /// <typeparam name="T1">The type of the first value.</typeparam>
        /// <typeparam name="T2">The type of the second value.</typeparam>
        /// <typeparam name="T3">The type of the third value.</typeparam>
        /// <typeparam name="TResult">The type of the result.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <param name="options">The optionals.</param>
        /// <param name="selector">The function combining the values; it runs only if every optional has a value.</param>
        /// <returns>The selector's result, or the first exceptional value in tuple order.</returns>
        public static Option<TResult, TException> Combine<T1, T2, T3, TResult, TException>(
            this (Option<T1, TException>, Option<T2, TException>, Option<T3, TException>) options,
            Func<T1, T2, T3, TResult> selector)
        {
            ArgumentNullException.ThrowIfNull(selector);
            var (option1, option2, option3) = options;
            if (!option1.HasValue) return Option.None<TResult, TException>(option1.Exception);
            if (!option2.HasValue) return Option.None<TResult, TException>(option2.Exception);
            if (!option3.HasValue) return Option.None<TResult, TException>(option3.Exception);
            return Option.Some<TResult, TException>(selector(option1.Value, option2.Value, option3.Value));
        }

        /// <summary>
        /// Combines four independent optionals into one, using a selector on their values.
        /// </summary>
        /// <typeparam name="T1">The type of the first value.</typeparam>
        /// <typeparam name="T2">The type of the second value.</typeparam>
        /// <typeparam name="T3">The type of the third value.</typeparam>
        /// <typeparam name="T4">The type of the fourth value.</typeparam>
        /// <typeparam name="TResult">The type of the result.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <param name="options">The optionals.</param>
        /// <param name="selector">The function combining the values; it runs only if every optional has a value.</param>
        /// <returns>The selector's result, or the first exceptional value in tuple order.</returns>
        public static Option<TResult, TException> Combine<T1, T2, T3, T4, TResult, TException>(
            this (Option<T1, TException>, Option<T2, TException>, Option<T3, TException>, Option<T4, TException>) options,
            Func<T1, T2, T3, T4, TResult> selector)
        {
            ArgumentNullException.ThrowIfNull(selector);
            var (option1, option2, option3, option4) = options;
            if (!option1.HasValue) return Option.None<TResult, TException>(option1.Exception);
            if (!option2.HasValue) return Option.None<TResult, TException>(option2.Exception);
            if (!option3.HasValue) return Option.None<TResult, TException>(option3.Exception);
            if (!option4.HasValue) return Option.None<TResult, TException>(option4.Exception);
            return Option.Some<TResult, TException>(selector(option1.Value, option2.Value, option3.Value, option4.Value));
        }
    }
}
