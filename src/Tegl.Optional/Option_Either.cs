using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.CompilerServices;

namespace Tegl.Optional
{
    /// <summary>
    /// Represents an optional value, along with a potential exceptional value.
    /// </summary>
    /// <typeparam name="T">The type of the value to be wrapped.</typeparam>
    /// <typeparam name="TException">A exceptional value describing the lack of an actual value.</typeparam>
    [Serializable]
    [DebuggerTypeProxy(typeof(OptionDebugView<,>))]
    [Union]
    public readonly struct Option<T, TException> : IEquatable<Option<T, TException>>, IComparable<Option<T, TException>>, Option<T, TException>.IUnionMembers
    {
        private readonly bool hasValue;
        [AllowNull] private readonly T value; // default(T) when no value is present
        [AllowNull] private readonly TException exception; // default(TException) when a value is present

        /// <summary>
        /// Checks if a value is present.
        /// </summary>
        public bool HasValue => hasValue;

        internal T Value => value;

        internal TException Exception => exception;

        internal Option([AllowNull] T value, [AllowNull] TException exception, bool hasValue)
        {
            this.value = value;
            this.hasValue = hasValue;
            this.exception = exception;
        }

        /// <summary>
        /// C# union member provider. The case types are <typeparamref name="T"/> (a value is present)
        /// and <typeparamref name="TException"/> (no value, with an exceptional value), so
        /// <c>option switch { T value => ..., TException error => ... }</c> is exhaustive.
        /// The members are implemented explicitly, so they don't change the public API of
        /// <see cref="Option{T, TException}"/>, and pattern matching uses <c>TryGetValue</c>, which never boxes.
        /// </summary>
        [SuppressMessage("Design", "CA1034:Nested types should not be visible", Justification = "C# union member providers must be a public interface nested in the union type.")]
        [SuppressMessage("Design", "CA1000:Do not declare static members on generic types", Justification = "Union conversions are static Create methods on the member provider.")]
        public interface IUnionMembers
        {
            /// <summary>
            /// Union conversion from a value: creates an optional containing the value.
            /// </summary>
            /// <param name="value">The value.</param>
            /// <returns>An optional containing the value.</returns>
            public static Option<T, TException> Create(T value) => new Option<T, TException>(value, default, true);

            /// <summary>
            /// Union conversion from an exceptional value: creates an empty optional with that exceptional value.
            /// </summary>
            /// <param name="exception">The exceptional value.</param>
            /// <returns>An empty optional with the exceptional value.</returns>
            public static Option<T, TException> Create(TException exception) => new Option<T, TException>(default, exception, false);

            /// <summary>
            /// Gets the contents of the union as an object (boxing fallback; pattern matching uses <c>TryGetValue</c>).
            /// </summary>
            object? Value { get; }

            /// <summary>
            /// Gets whether the contents of the union are non-null.
            /// </summary>
            bool HasValue { get; }

            /// <summary>
            /// Gets the value if present and non-null.
            /// </summary>
            /// <param name="value">The value.</param>
            /// <returns>True if a non-null value is present.</returns>
            bool TryGetValue(out T value);

            /// <summary>
            /// Gets the exceptional value if no value is present and the exceptional value is non-null.
            /// </summary>
            /// <param name="exception">The exceptional value.</param>
            /// <returns>True if a non-null exceptional value is present.</returns>
            bool TryGetValue(out TException exception);
        }

        object? IUnionMembers.Value => hasValue ? value : exception;

        bool IUnionMembers.HasValue => hasValue
            ? !TypeInfo<T>.CanBeNull || value != null
            : !TypeInfo<TException>.CanBeNull || exception != null;

        bool IUnionMembers.TryGetValue(out T value)
        {
            value = this.value;
            return hasValue && (!TypeInfo<T>.CanBeNull || value != null);
        }

        bool IUnionMembers.TryGetValue(out TException exception)
        {
            exception = this.exception;
            return !hasValue && (!TypeInfo<TException>.CanBeNull || exception != null);
        }

        /// <summary>
        /// Determines whether two optionals are equal.
        /// </summary>
        /// <param name="other">The optional to compare with the current one.</param>
        /// <returns>A boolean indicating whether or not the optionals are equal.</returns>
        public bool Equals(Option<T, TException> other)
        {
            if (!hasValue && !other.hasValue)
            {
                return EqualityComparer<TException>.Default.Equals(exception, other.exception);
            }
            else if (hasValue && other.hasValue)
            {
                return EqualityComparer<T>.Default.Equals(value, other.value);
            }

            return false;
        }

        /// <summary>
        /// Determines whether two optionals are equal.
        /// </summary>
        /// <param name="obj">The optional to compare with the current one.</param>
        /// <returns>A boolean indicating whether or not the optionals are equal.</returns>
        public override bool Equals(object? obj) => obj is Option<T, TException> ? Equals((Option<T, TException>)obj) : false;

        /// <summary>
        /// Determines whether two optionals are equal.
        /// </summary>
        /// <param name="left">The first optional to compare.</param>
        /// <param name="right">The second optional to compare.</param>
        /// <returns>A boolean indicating whether or not the optionals are equal.</returns>
        public static bool operator ==(Option<T, TException> left, Option<T, TException> right) => left.Equals(right);

        /// <summary>
        /// Determines whether two optionals are unequal.
        /// </summary>
        /// <param name="left">The first optional to compare.</param>
        /// <param name="right">The second optional to compare.</param>
        /// <returns>A boolean indicating whether or not the optionals are unequal.</returns>
        public static bool operator !=(Option<T, TException> left, Option<T, TException> right) => !left.Equals(right);

        /// <summary>
        /// Generates a hash code for the current optional.
        /// </summary>
        /// <returns>A hash code for the current optional.</returns>
        public override int GetHashCode()
        {
            if (hasValue)
            {
                if (value == null)
                {
                    return 1;
                }

                return value.GetHashCode();
            }

            if (exception == null)
            {
                return 0;
            }

            return exception.GetHashCode();
        }


        /// <summary>
        /// Compares the relative order of two optionals. An empty optional is
        /// ordered by its exceptional value and always before a non-empty one.
        /// </summary>
        /// <param name="other">The optional to compare with the current one.</param>
        /// <returns>An integer indicating the relative order of the optionals being compared.</returns>
        public int CompareTo(Option<T, TException> other)
        {
            if (hasValue && !other.hasValue) return 1;
            if (!hasValue && other.hasValue) return -1;

            return hasValue
                ? Comparer<T>.Default.Compare(value, other.value)
                : Comparer<TException>.Default.Compare(exception, other.exception);
        }

        /// <summary>
        /// Determines if an optional is less than another optional.
        /// </summary>
        /// <param name="left">The first optional to compare.</param>
        /// <param name="right">The second optional to compare.</param>
        /// <returns>A boolean indicating whether or not the left optional is less than the right optional.</returns>
        public static bool operator <(Option<T, TException> left, Option<T, TException> right) => left.CompareTo(right) < 0;

        /// <summary>
        /// Determines if an optional is less than or equal to another optional.
        /// </summary>
        /// <param name="left">The first optional to compare.</param>
        /// <param name="right">The second optional to compare.</param>
        /// <returns>A boolean indicating whether or not the left optional is less than or equal the right optional.</returns>
        public static bool operator <=(Option<T, TException> left, Option<T, TException> right) => left.CompareTo(right) <= 0;

        /// <summary>
        /// Determines if an optional is greater than another optional.
        /// </summary>
        /// <param name="left">The first optional to compare.</param>
        /// <param name="right">The second optional to compare.</param>
        /// <returns>A boolean indicating whether or not the left optional is greater than the right optional.</returns>
        public static bool operator >(Option<T, TException> left, Option<T, TException> right) => left.CompareTo(right) > 0;

        /// <summary>
        /// Determines if an optional is greater than or equal to another optional.
        /// </summary>
        /// <param name="left">The first optional to compare.</param>
        /// <param name="right">The second optional to compare.</param>
        /// <returns>A boolean indicating whether or not the left optional is greater than or equal the right optional.</returns>
        public static bool operator >=(Option<T, TException> left, Option<T, TException> right) => left.CompareTo(right) >= 0;

        /// <summary>
        /// Returns a string that represents the current optional.
        /// </summary>
        /// <returns>A string that represents the current optional.</returns>
        public override string ToString()
        {
            if (hasValue)
            {
                if (value == null)
                {
                    return "Some(null)";
                }

                return string.Format(CultureInfo.CurrentCulture, "Some({0})", value);
            }

            if (exception == null)
            {
                return "None(null)";
            }

            return string.Format(CultureInfo.CurrentCulture, "None({0})", exception);
        }

        /// <summary>
        /// Converts the current optional into an enumerable with one or zero elements.
        /// </summary>
        /// <returns>A corresponding enumerable.</returns>
        public IEnumerable<T> ToEnumerable()
        {
            if (hasValue)
            {
                yield return value;
            }
        }

        /// <summary>
        /// Returns an enumerator for the optional.
        /// </summary>
        /// <returns>The enumerator.</returns>
        public OptionEnumerator<T> GetEnumerator() => new OptionEnumerator<T>(value, hasValue);

        /// <summary>
        /// Determines if the current optional contains a specified value.
        /// </summary>
        /// <param name="value">The value to locate.</param>
        /// <returns>A boolean indicating whether or not the value was found.</returns>
        public bool Contains(T value)
        {
            if (hasValue)
            {
                if (this.value == null)
                {
                    return value == null;
                }

                return this.value.Equals(value);
            }

            return false;
        }

        /// <summary>
        /// Determines if the current optional contains a value 
        /// satisfying a specified predicate.
        /// </summary>
        /// <param name="predicate">The predicate.</param>
        /// <returns>A boolean indicating whether or not the predicate was satisfied.</returns>
        public bool Exists(Func<T, bool> predicate)
        {
            ArgumentNullException.ThrowIfNull(predicate);
            return hasValue && predicate(value);
        }

        /// <summary>
        /// Returns the existing value if present, and otherwise an alternative value.
        /// </summary>
        /// <param name="alternative">The alternative value.</param>
        /// <returns>The existing or alternative value.</returns>
        public T ValueOr(T alternative) => hasValue ? value : alternative;

        /// <summary>
        /// Returns the existing value if present, and otherwise an alternative value.
        /// </summary>
        /// <param name="alternativeFactory">A factory function to create an alternative value.</param>
        /// <returns>The existing or alternative value.</returns>
        public T ValueOr(Func<T> alternativeFactory)
        {
            ArgumentNullException.ThrowIfNull(alternativeFactory);
            return hasValue ? value : alternativeFactory();
        }

        /// <summary>
        /// Returns the existing value if present, and otherwise an alternative value.
        /// </summary>
        /// <param name="alternativeFactory">A factory function to map the exceptional value to an alternative value.</param>
        /// <returns>The existing or alternative value.</returns>
        public T ValueOr(Func<TException, T> alternativeFactory)
        {
            ArgumentNullException.ThrowIfNull(alternativeFactory);
            return hasValue ? value : alternativeFactory(exception);
        }

        /// <summary>
        /// Uses an alternative value, if no existing value is present.
        /// </summary>
        /// <param name="alternative">The alternative value.</param>
        /// <returns>A new optional, containing either the existing or alternative value.</returns>
        public Option<T, TException> Or(T alternative) => hasValue ? this : Option.Some<T, TException>(alternative);

        /// <summary>
        /// Uses an alternative value, if no existing value is present.
        /// </summary>
        /// <param name="alternativeFactory">A factory function to create an alternative value.</param>
        /// <returns>A new optional, containing either the existing or alternative value.</returns>
        public Option<T, TException> Or(Func<T> alternativeFactory)
        {
            ArgumentNullException.ThrowIfNull(alternativeFactory);
            return hasValue ? this : Option.Some<T, TException>(alternativeFactory());
        }

        /// <summary>
        /// Uses an alternative value, if no existing value is present.
        /// </summary>
        /// <param name="alternativeFactory">A factory function to map the exceptional value to an alternative value.</param>
        /// <returns>A new optional, containing either the existing or alternative value.</returns>
        public Option<T, TException> Or(Func<TException, T> alternativeFactory)
        {
            ArgumentNullException.ThrowIfNull(alternativeFactory);
            return hasValue ? this : Option.Some<T, TException>(alternativeFactory(exception));
        }

        /// <summary>
        /// Uses an alternative optional, if no existing value is present.
        /// </summary>
        /// <param name="alternativeOption">The alternative optional.</param>
        /// <returns>The alternative optional, if no value is present, otherwise itself.</returns>
        public Option<T, TException> Else(Option<T, TException> alternativeOption) => hasValue ? this : alternativeOption;

        /// <summary>
        /// Uses an alternative optional, if no existing value is present.
        /// </summary>
        /// <param name="alternativeOptionFactory">A factory function to create an alternative optional.</param>
        /// <returns>The alternative optional, if no value is present, otherwise itself.</returns>
        public Option<T, TException> Else(Func<Option<T, TException>> alternativeOptionFactory)
        {
            ArgumentNullException.ThrowIfNull(alternativeOptionFactory);
            return hasValue ? this : alternativeOptionFactory();
        }

        /// <summary>
        /// Uses an alternative optional, if no existing value is present.
        /// </summary>
        /// <param name="alternativeOptionFactory">A factory function to map the exceptional value to an alternative optional.</param>
        /// <returns>The alternative optional, if no value is present, otherwise itself.</returns>
        public Option<T, TException> Else(Func<TException, Option<T, TException>> alternativeOptionFactory)
        {
            ArgumentNullException.ThrowIfNull(alternativeOptionFactory);
            return hasValue ? this : alternativeOptionFactory(exception);
        }

        /// <summary>
        /// Forgets any attached exceptional value.
        /// </summary>
        /// <returns>An optional without an exceptional value.</returns>
        public Option<T> WithoutException()
        {
            return hasValue
                ? Option.Some(value)
                : Option.None<T>();
        }

        /// <summary>
        /// Evaluates a specified function, based on whether a value is present or not.
        /// </summary>
        /// <param name="some">The function to evaluate if the value is present.</param>
        /// <param name="none">The function to evaluate if the value is missing.</param>
        /// <returns>The result of the evaluated function.</returns>
        public TResult Match<TResult>(Func<T, TResult> some, Func<TException, TResult> none)
        {
            ArgumentNullException.ThrowIfNull(some);
            ArgumentNullException.ThrowIfNull(none);
            return hasValue ? some(value) : none(exception);
        }

        /// <summary>
        /// Evaluates a specified action, based on whether a value is present or not.
        /// </summary>
        /// <param name="some">The action to evaluate if the value is present.</param>
        /// <param name="none">The action to evaluate if the value is missing.</param>
        public void Match(Action<T> some, Action<TException> none)
        {
            ArgumentNullException.ThrowIfNull(some);
            ArgumentNullException.ThrowIfNull(none);

            if (hasValue)
            {
                some(value);
            }
            else
            {
                none(exception);
            }
        }

        /// <summary>
        /// Evaluates a specified action if a value is present.
        /// </summary>
        /// <param name="some">The action to evaluate if the value is present.</param>
        public void MatchSome(Action<T> some)
        {
            ArgumentNullException.ThrowIfNull(some);

            if (hasValue)
            {
                some(value);
            }
        }

        /// <summary>
        /// Evaluates a specified action if no value is present.
        /// </summary>
        /// <param name="none">The action to evaluate if the value is missing.</param>
        public void MatchNone(Action<TException> none)
        {
            ArgumentNullException.ThrowIfNull(none);

            if (!hasValue)
            {
                none(exception);
            }
        }

        /// <summary>
        /// Gets the value if one is present.
        /// </summary>
        /// <remarks>
        /// Returns <see langword="true"/> for an optional containing <see langword="null"/>. Pattern matching
        /// (<c>option is T value</c>) does not match a <see langword="null"/> value, like any type pattern.
        /// </remarks>
        /// <param name="value">The value if present; otherwise, the default value of <typeparamref name="T"/>.</param>
        /// <returns><see langword="true"/> if a value is present; otherwise, <see langword="false"/>.</returns>
        public bool TryGetValue([MaybeNullWhen(false)] out T value)
        {
            value = this.value;
            return hasValue;
        }

        /// <summary>
        /// Gets the exceptional value if no value is present.
        /// </summary>
        /// <remarks>
        /// Returns <see langword="true"/> for an exceptional value of <see langword="null"/>. Use this, or
        /// <c>Match</c>, rather than a <c>switch</c> when <typeparamref name="T"/> and <typeparamref name="TException"/>
        /// are the same type: a type pattern cannot tell the two cases apart.
        /// </remarks>
        /// <param name="exception">The exceptional value if no value is present; otherwise, the default value of <typeparamref name="TException"/>.</param>
        /// <returns><see langword="true"/> if no value is present; otherwise, <see langword="false"/>.</returns>
        public bool TryGetException([MaybeNullWhen(false)] out TException exception)
        {
            exception = this.exception;
            return !hasValue;
        }

        /// <summary>
        /// Executes a specified action on the value, if present, and returns the optional unchanged.
        /// Use it for side effects (logging, metrics, saving) in the middle of a chain.
        /// </summary>
        /// <param name="some">The action to execute if the value is present.</param>
        /// <returns>This optional.</returns>
        /// <remarks>
        /// A lambda returning a <see cref="Task"/> is a compile error here (use <c>TapAsync</c>), but one returning a
        /// <see cref="ValueTask"/> binds to this overload and is not awaited; analyzer CA2012 reports it.
        /// </remarks>
        public Option<T, TException> Tap(Action<T> some)
        {
            ArgumentNullException.ThrowIfNull(some);

            if (hasValue)
            {
                some(value);
            }

            return this;
        }

        /// <summary>
        /// Not supported: the action returns a task, which <c>Tap</c> would not await. Use <c>TapAsync</c>.
        /// </summary>
        /// <param name="some">The asynchronous action.</param>
        /// <returns>Never returns.</returns>
        [Obsolete("The action returns a task, which Tap would not await. Use TapAsync (namespace Tegl.Optional.Async).", error: true)]
        [EditorBrowsable(EditorBrowsableState.Never)]
        public Option<T, TException> Tap(Func<T, Task> some) => throw new NotSupportedException("Use TapAsync.");

        /// <summary>
        /// Executes a specified action on the exceptional value, if no value is present, and returns the optional unchanged.
        /// </summary>
        /// <param name="none">The action to execute if the value is missing, given the exceptional value.</param>
        /// <returns>This optional.</returns>
        public Option<T, TException> TapException(Action<TException> none)
        {
            ArgumentNullException.ThrowIfNull(none);

            if (!hasValue)
            {
                none(exception);
            }

            return this;
        }

        /// <summary>
        /// Not supported: the action returns a task, which <c>TapException</c> would not await. Use <c>TapExceptionAsync</c>.
        /// </summary>
        /// <param name="none">The asynchronous action.</param>
        /// <returns>Never returns.</returns>
        [Obsolete("The action returns a task, which TapException would not await. Use TapExceptionAsync (namespace Tegl.Optional.Async).", error: true)]
        [EditorBrowsable(EditorBrowsableState.Never)]
        public Option<T, TException> TapException(Func<TException, Task> none) => throw new NotSupportedException("Use TapExceptionAsync.");

        /// <summary>
        /// Transforms the inner value in an optional.
        /// If the instance is empty, an empty optional is returned.
        /// </summary>
        /// <param name="mapping">The transformation function.</param>
        /// <returns>The transformed optional.</returns>
        public Option<TResult, TException> Map<TResult>(Func<T, TResult> mapping)
        {
            ArgumentNullException.ThrowIfNull(mapping);

            return hasValue
                ? Option.Some<TResult, TException>(mapping(value))
                : Option.None<TResult, TException>(exception);
        }

        /// <summary>
        /// Transforms the exceptional value in an optional.
        /// If the instance is not empty, no transformation is carried out.
        /// </summary>
        /// <param name="mapping">The transformation function.</param>
        /// <returns>The transformed optional.</returns>
        public Option<T, TExceptionResult> MapException<TExceptionResult>(Func<TException, TExceptionResult> mapping)
        {
            ArgumentNullException.ThrowIfNull(mapping);

            return hasValue
                ? Option.Some<T, TExceptionResult>(value)
                : Option.None<T, TExceptionResult>(mapping(exception));
        }

        /// <summary>
        /// Transforms the inner value in an optional
        /// into another optional. The result is flattened, 
        /// and if either is empty, an empty optional is returned.
        /// </summary>
        /// <param name="mapping">The transformation function.</param>
        /// <returns>The transformed optional.</returns>
        public Option<TResult, TException> FlatMap<TResult>(Func<T, Option<TResult, TException>> mapping)
        {
            ArgumentNullException.ThrowIfNull(mapping);

            return hasValue
                ? mapping(value)
                : Option.None<TResult, TException>(exception);
        }

        /// <summary>
        /// Transforms the inner value in an optional
        /// into another optional. The result is flattened, 
        /// and if either is empty, an empty optional is returned, 
        /// with a specified exceptional value.
        /// </summary>
        /// <param name="mapping">The transformation function.</param>
        /// <param name="exception">The exceptional value to attach.</param>
        /// <returns>The transformed optional.</returns>
        public Option<TResult, TException> FlatMap<TResult>(Func<T, Option<TResult>> mapping, TException exception)
        {
            ArgumentNullException.ThrowIfNull(mapping);
            return FlatMap(value => mapping(value).WithException(exception));
        }

        /// <summary>
        /// Transforms the inner value in an optional
        /// into another optional. The result is flattened, 
        /// and if either is empty, an empty optional is returned, 
        /// with a specified exceptional value.
        /// </summary>
        /// <param name="mapping">The transformation function.</param>
        /// <param name="exceptionFactory">A factory function to create an exceptional value to attach.</param>
        /// <returns>The transformed optional.</returns>
        public Option<TResult, TException> FlatMap<TResult>(Func<T, Option<TResult>> mapping, Func<TException> exceptionFactory)
        {
            ArgumentNullException.ThrowIfNull(mapping);
            ArgumentNullException.ThrowIfNull(exceptionFactory);
            return FlatMap(value => mapping(value).WithException(exceptionFactory));
        }

        /// <summary>
        /// Empties an optional, and attaches an exceptional value, 
        /// if a specified condition is not satisfied.
        /// </summary>
        /// <param name="condition">The condition.</param>
        /// <param name="exception">The exceptional value to attach.</param>
        /// <returns>The filtered optional.</returns>
        public Option<T, TException> Filter(bool condition, TException exception) =>
            hasValue && !condition ? Option.None<T, TException>(exception) : this;

        /// <summary>
        /// Empties an optional, and attaches an exceptional value, 
        /// if a specified condition is not satisfied.
        /// </summary>
        /// <param name="condition">The condition.</param>
        /// <param name="exceptionFactory">A factory function to create an exceptional value to attach.</param>
        /// <returns>The filtered optional.</returns>
        public Option<T, TException> Filter(bool condition, Func<TException> exceptionFactory)
        {
            ArgumentNullException.ThrowIfNull(exceptionFactory);
            return hasValue && !condition ? Option.None<T, TException>(exceptionFactory()) : this;
        }

        /// <summary>
        /// Empties an optional, and attaches an exceptional value, 
        /// if a specified predicate is not satisfied.
        /// </summary>
        /// <param name="predicate">The predicate.</param>
        /// <param name="exception">The exceptional value to attach.</param>
        /// <returns>The filtered optional.</returns>
        public Option<T, TException> Filter(Func<T, bool> predicate, TException exception)
        {
            ArgumentNullException.ThrowIfNull(predicate);
            return hasValue && !predicate(value) ? Option.None<T, TException>(exception) : this;
        }

        /// <summary>
        /// Empties an optional, and attaches an exceptional value, 
        /// if a specified predicate is not satisfied.
        /// </summary>
        /// <param name="predicate">The predicate.</param>
        /// <param name="exceptionFactory">A factory function to create an exceptional value to attach.</param>
        /// <returns>The filtered optional.</returns>
        public Option<T, TException> Filter(Func<T, bool> predicate, Func<TException> exceptionFactory)
        {
            ArgumentNullException.ThrowIfNull(predicate);
            ArgumentNullException.ThrowIfNull(exceptionFactory);
            return hasValue && !predicate(value) ? Option.None<T, TException>(exceptionFactory()) : this;
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Only used by the debugger.")]
    internal sealed class OptionDebugView<T, TException>
    {
        private readonly Option<T, TException> option;

        public bool HasValue => option.HasValue;
        public T Value => option.Value;
        public TException Exception => option.Exception;

        public OptionDebugView(Option<T, TException> option)
        {
            this.option = option;
        }

        public override string ToString() => option.ToString();
    }
}
