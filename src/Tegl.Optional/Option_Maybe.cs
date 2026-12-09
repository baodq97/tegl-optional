using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.CompilerServices;

namespace Tegl.Optional
{
    /// <summary>
    /// Represents an optional value.
    /// </summary>
    /// <typeparam name="T">The type of the value to be wrapped.</typeparam>
    [Serializable]
    [DebuggerTypeProxy(typeof(OptionDebugView<>))]
    [Union]
    public readonly struct Option<T> : IEquatable<Option<T>>, IComparable<Option<T>>, Option<T>.IUnionMembers
    {
        private readonly bool hasValue;
        [AllowNull] private readonly T value; // default(T) when no value is present

        /// <summary>
        /// Checks if a value is present.
        /// </summary>
        public bool HasValue => hasValue;

        internal T Value => value;

        internal Option([AllowNull] T value, bool hasValue)
        {
            this.value = value;
            this.hasValue = hasValue;
        }

        /// <summary>
        /// C# union member provider. The case types are <typeparamref name="T"/> (a value is present)
        /// and <see cref="None"/> (no value), so <c>option switch { T value => ..., None => ... }</c>
        /// is exhaustive, and omitting the <see cref="None"/> arm is reported by the compiler (CS8509).
        /// The members are implemented explicitly, so they don't change the public API of
        /// <see cref="Option{T}"/>, and pattern matching uses <c>TryGetValue</c>, which never boxes.
        /// </summary>
        /// <remarks>
        /// Some(null) has null contents: it is matched by the <c>null</c> pattern, not by
        /// <typeparamref name="T"/>. With nullable reference types enabled, a switch over
        /// <c>Option&lt;string?&gt;</c> needs a <c>null</c> arm, while <c>Option&lt;string&gt;</c> does not.
        /// </remarks>
        [SuppressMessage("Design", "CA1034:Nested types should not be visible", Justification = "C# union member providers must be a public interface nested in the union type.")]
        [SuppressMessage("Design", "CA1000:Do not declare static members on generic types", Justification = "Union conversions are static Create methods on the member provider.")]
        public interface IUnionMembers
        {
            /// <summary>
            /// Union conversion from a value: creates an optional containing the value.
            /// </summary>
            /// <param name="value">The value.</param>
            /// <returns>An optional containing the value.</returns>
            public static Option<T> Create(T value) => new Option<T>(value, true);

            /// <summary>
            /// Union conversion from <see cref="None"/>: creates an empty optional.
            /// </summary>
            /// <param name="none">The empty case.</param>
            /// <returns>An empty optional.</returns>
            public static Option<T> Create(None none) => default;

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
            /// Gets the empty case if no value is present.
            /// </summary>
            /// <param name="none">The empty case.</param>
            /// <returns>True if no value is present.</returns>
            bool TryGetValue(out None none);
        }

        object? IUnionMembers.Value => hasValue ? value : default(None);

        bool IUnionMembers.HasValue => !hasValue || !TypeInfo<T>.CanBeNull || value != null;

        bool IUnionMembers.TryGetValue(out T value)
        {
            value = this.value;
            return hasValue && (!TypeInfo<T>.CanBeNull || value != null);
        }

        bool IUnionMembers.TryGetValue(out None none)
        {
            none = default;
            return !hasValue;
        }

        /// <summary>
        /// Determines whether two optionals are equal.
        /// </summary>
        /// <param name="other">The optional to compare with the current one.</param>
        /// <returns>A boolean indicating whether or not the optionals are equal.</returns>
        public bool Equals(Option<T> other)
        {
            if (!hasValue && !other.hasValue)
            {
                return true;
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
        public override bool Equals(object? obj) => obj is Option<T> ? Equals((Option<T>)obj) : false;

        /// <summary>
        /// Determines whether two optionals are equal.
        /// </summary>
        /// <param name="left">The first optional to compare.</param>
        /// <param name="right">The second optional to compare.</param>
        /// <returns>A boolean indicating whether or not the optionals are equal.</returns>
        public static bool operator ==(Option<T> left, Option<T> right) => left.Equals(right);

        /// <summary>
        /// Determines whether two optionals are unequal.
        /// </summary>
        /// <param name="left">The first optional to compare.</param>
        /// <param name="right">The second optional to compare.</param>
        /// <returns>A boolean indicating whether or not the optionals are unequal.</returns>
        public static bool operator !=(Option<T> left, Option<T> right) => !left.Equals(right);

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

            return 0;
        }

        /// <summary>
        /// Compares the relative order of two optionals. An empty optional is
        /// ordered before a non-empty one.
        /// </summary>
        /// <param name="other">The optional to compare with the current one.</param>
        /// <returns>An integer indicating the relative order of the optionals being compared.</returns>
        public int CompareTo(Option<T> other)
        {
            if (hasValue && !other.hasValue) return 1;
            if (!hasValue && other.hasValue) return -1;
            return Comparer<T>.Default.Compare(value, other.value);
        }

        /// <summary>
        /// Determines if an optional is less than another optional.
        /// </summary>
        /// <param name="left">The first optional to compare.</param>
        /// <param name="right">The second optional to compare.</param>
        /// <returns>A boolean indicating whether or not the left optional is less than the right optional.</returns>
        public static bool operator <(Option<T> left, Option<T> right) => left.CompareTo(right) < 0;

        /// <summary>
        /// Determines if an optional is less than or equal to another optional.
        /// </summary>
        /// <param name="left">The first optional to compare.</param>
        /// <param name="right">The second optional to compare.</param>
        /// <returns>A boolean indicating whether or not the left optional is less than or equal the right optional.</returns>
        public static bool operator <=(Option<T> left, Option<T> right) => left.CompareTo(right) <= 0;

        /// <summary>
        /// Determines if an optional is greater than another optional.
        /// </summary>
        /// <param name="left">The first optional to compare.</param>
        /// <param name="right">The second optional to compare.</param>
        /// <returns>A boolean indicating whether or not the left optional is greater than the right optional.</returns>
        public static bool operator >(Option<T> left, Option<T> right) => left.CompareTo(right) > 0;

        /// <summary>
        /// Determines if an optional is greater than or equal to another optional.
        /// </summary>
        /// <param name="left">The first optional to compare.</param>
        /// <param name="right">The second optional to compare.</param>
        /// <returns>A boolean indicating whether or not the left optional is greater than or equal the right optional.</returns>
        public static bool operator >=(Option<T> left, Option<T> right) => left.CompareTo(right) >= 0;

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

            return "None";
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
        /// Uses an alternative value, if no existing value is present.
        /// </summary>
        /// <param name="alternative">The alternative value.</param>
        /// <returns>A new optional, containing either the existing or alternative value.</returns>
        public Option<T> Or(T alternative) => hasValue ? this : Option.Some(alternative);

        /// <summary>
        /// Uses an alternative value, if no existing value is present.
        /// </summary>
        /// <param name="alternativeFactory">A factory function to create an alternative value.</param>
        /// <returns>A new optional, containing either the existing or alternative value.</returns>
        public Option<T> Or(Func<T> alternativeFactory)
        {
            ArgumentNullException.ThrowIfNull(alternativeFactory);
            return hasValue ? this : Option.Some(alternativeFactory());
        }

        /// <summary>
        /// Uses an alternative optional, if no existing value is present.
        /// </summary>
        /// <param name="alternativeOption">The alternative optional.</param>
        /// <returns>The alternative optional, if no value is present, otherwise itself.</returns>
        public Option<T> Else(Option<T> alternativeOption) => hasValue ? this : alternativeOption;

        /// <summary>
        /// Uses an alternative optional, if no existing value is present.
        /// </summary>
        /// <param name="alternativeOptionFactory">A factory function to create an alternative optional.</param>
        /// <returns>The alternative optional, if no value is present, otherwise itself.</returns>
        public Option<T> Else(Func<Option<T>> alternativeOptionFactory)
        {
            ArgumentNullException.ThrowIfNull(alternativeOptionFactory);
            return hasValue ? this : alternativeOptionFactory();
        }

        /// <summary>
        /// Attaches an exceptional value to an empty optional.
        /// </summary>
        /// <param name="exception">The exceptional value to attach.</param>
        /// <returns>An optional with an exceptional value.</returns>
        public Option<T, TException> WithException<TException>(TException exception)
        {
            return hasValue
                ? Option.Some<T, TException>(value)
                : Option.None<T, TException>(exception);
        }

        /// <summary>
        /// Attaches an exceptional value to an empty optional.
        /// </summary>
        /// <param name="exceptionFactory">A factory function to create an exceptional value to attach.</param>
        /// <returns>An optional with an exceptional value.</returns>
        public Option<T, TException> WithException<TException>(Func<TException> exceptionFactory)
        {
            ArgumentNullException.ThrowIfNull(exceptionFactory);

            return hasValue
                ? Option.Some<T, TException>(value)
                : Option.None<T, TException>(exceptionFactory());
        }

        /// <summary>
        /// Evaluates a specified function, based on whether a value is present or not.
        /// </summary>
        /// <param name="some">The function to evaluate if the value is present.</param>
        /// <param name="none">The function to evaluate if the value is missing.</param>
        /// <returns>The result of the evaluated function.</returns>
        public TResult Match<TResult>(Func<T, TResult> some, Func<TResult> none)
        {
            ArgumentNullException.ThrowIfNull(some);
            ArgumentNullException.ThrowIfNull(none);
            return hasValue ? some(value) : none();
        }

        /// <summary>
        /// Evaluates a specified action, based on whether a value is present or not.
        /// </summary>
        /// <param name="some">The action to evaluate if the value is present.</param>
        /// <param name="none">The action to evaluate if the value is missing.</param>
        public void Match(Action<T> some, Action none)
        {
            ArgumentNullException.ThrowIfNull(some);
            ArgumentNullException.ThrowIfNull(none);

            if (hasValue)
            {
                some(value);
            }
            else
            {
                none();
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
        public void MatchNone(Action none)
        {
            ArgumentNullException.ThrowIfNull(none);

            if (!hasValue)
            {
                none();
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
        /// Executes a specified action on the value, if present, and returns the optional unchanged.
        /// Use it for side effects (logging, metrics, saving) in the middle of a chain.
        /// </summary>
        /// <param name="some">The action to execute if the value is present.</param>
        /// <returns>This optional.</returns>
        /// <remarks>
        /// A lambda returning a <see cref="Task"/> is a compile error here (use <c>TapAsync</c>), but one returning a
        /// <see cref="ValueTask"/> binds to this overload and is not awaited; analyzer CA2012 reports it.
        /// </remarks>
        public Option<T> Tap(Action<T> some)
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
        public Option<T> Tap(Func<T, Task> some) => throw new NotSupportedException("Use TapAsync.");

        /// <summary>
        /// Executes a specified action if no value is present, and returns the optional unchanged.
        /// </summary>
        /// <param name="none">The action to execute if the value is missing.</param>
        /// <returns>This optional.</returns>
        public Option<T> TapNone(Action none)
        {
            ArgumentNullException.ThrowIfNull(none);

            if (!hasValue)
            {
                none();
            }

            return this;
        }

        /// <summary>
        /// Not supported: the action returns a task, which <c>TapNone</c> would not await. Use <c>TapNoneAsync</c>.
        /// </summary>
        /// <param name="none">The asynchronous action.</param>
        /// <returns>Never returns.</returns>
        [Obsolete("The action returns a task, which TapNone would not await. Use TapNoneAsync (namespace Tegl.Optional.Async).", error: true)]
        [EditorBrowsable(EditorBrowsableState.Never)]
        public Option<T> TapNone(Func<Task> none) => throw new NotSupportedException("Use TapNoneAsync.");

        /// <summary>
        /// Transforms the inner value in an optional.
        /// If the instance is empty, an empty optional is returned.
        /// </summary>
        /// <param name="mapping">The transformation function.</param>
        /// <returns>The transformed optional.</returns>
        public Option<TResult> Map<TResult>(Func<T, TResult> mapping)
        {
            ArgumentNullException.ThrowIfNull(mapping);

            return hasValue
                ? Option.Some(mapping(value))
                : Option.None<TResult>();
        }

        /// <summary>
        /// Transforms the inner value in an optional
        /// into another optional. The result is flattened, 
        /// and if either is empty, an empty optional is returned.
        /// </summary>
        /// <param name="mapping">The transformation function.</param>
        /// <returns>The transformed optional.</returns>
        public Option<TResult> FlatMap<TResult>(Func<T, Option<TResult>> mapping)
        {
            ArgumentNullException.ThrowIfNull(mapping);

            return hasValue
                ? mapping(value)
                : Option.None<TResult>();
        }

        /// <summary>
        /// Transforms the inner value in an optional
        /// into another optional. The result is flattened, 
        /// and if either is empty, an empty optional is returned.
        /// If the option contains an exception, it is removed.
        /// </summary>
        /// <param name="mapping">The transformation function.</param>
        /// <returns>The transformed optional.</returns>
        public Option<TResult> FlatMap<TResult, TException>(Func<T, Option<TResult, TException>> mapping)
        {
            ArgumentNullException.ThrowIfNull(mapping);
            return FlatMap(value => mapping(value).WithoutException());
        }

        /// <summary>
        /// Empties an optional if a specified condition
        /// is not satisfied.
        /// </summary>
        /// <param name="condition">The condition.</param>
        /// <returns>The filtered optional.</returns>
        public Option<T> Filter(bool condition) => hasValue && !condition ? Option.None<T>() : this;

        /// <summary>
        /// Empties an optional if a specified predicate
        /// is not satisfied.
        /// </summary>
        /// <param name="predicate">The predicate.</param>
        /// <returns>The filtered optional.</returns>
        public Option<T> Filter(Func<T, bool> predicate)
        {
            ArgumentNullException.ThrowIfNull(predicate);
            return hasValue && !predicate(value) ? Option.None<T>() : this;
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Only used by the debugger.")]
    internal sealed class OptionDebugView<T>
    {
        private readonly Option<T> option;

        public bool HasValue => option.HasValue;
        public T Value => option.Value;

        public OptionDebugView(Option<T> option)
        {
            this.option = option;
        }

        public override string ToString() => option.ToString();
    }
}
