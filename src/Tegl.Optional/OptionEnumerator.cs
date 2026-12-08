using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace Tegl.Optional
{
    /// <summary>
    /// Enumerates the value of an optional, if present. Returned by <see cref="Option{T}.GetEnumerator"/>
    /// and <see cref="Option{T, TException}.GetEnumerator"/>, so <c>foreach</c> over an optional
    /// does not allocate.
    /// </summary>
    /// <typeparam name="T">The type of the value.</typeparam>
    [SuppressMessage("Performance", "CA1815:Override equals and operator equals on value types", Justification = "Enumerators are not compared; this matches the BCL's struct enumerators.")]
    public struct OptionEnumerator<T> : IEnumerator<T>
    {
        [AllowNull] private readonly T value;
        private bool remaining;

        internal OptionEnumerator([AllowNull] T value, bool hasValue)
        {
            this.value = value;
            remaining = hasValue;
        }

        /// <summary>
        /// Gets the value of the optional. Only valid after <see cref="MoveNext"/> returned true.
        /// </summary>
        public readonly T Current => value;

        readonly object? IEnumerator.Current => value;

        /// <summary>
        /// Advances to the value of the optional.
        /// </summary>
        /// <returns>True the first time if a value is present; otherwise false.</returns>
        public bool MoveNext()
        {
            if (!remaining) return false;
            remaining = false;
            return true;
        }

        void IEnumerator.Reset() => throw new NotSupportedException();

        /// <summary>
        /// Releases the enumerator. Does nothing.
        /// </summary>
        public readonly void Dispose()
        {
        }
    }
}
