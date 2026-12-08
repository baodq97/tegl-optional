using System;

namespace Tegl.Optional
{
    /// <summary>
    /// The empty case of <see cref="Option{T}"/>. Converts implicitly to any <see cref="Option{T}"/>
    /// (<c>Option&lt;int&gt; none = new None();</c>) and is matched in switch expressions
    /// (<c>option switch { int value => ..., None => ... }</c>).
    /// </summary>
    public readonly struct None : IEquatable<None>
    {
        /// <summary>
        /// Determines whether two <see cref="None"/> values are equal; they always are.
        /// </summary>
        /// <param name="other">The value to compare with.</param>
        /// <returns>Always true.</returns>
        public bool Equals(None other) => true;

        /// <summary>
        /// Determines whether an object is a <see cref="None"/> value.
        /// </summary>
        /// <param name="obj">The object to compare with.</param>
        /// <returns>True if <paramref name="obj"/> is a <see cref="None"/> value.</returns>
        public override bool Equals(object? obj) => obj is None;

        /// <summary>
        /// Returns the hash code shared by all <see cref="None"/> values.
        /// </summary>
        /// <returns>Zero.</returns>
        public override int GetHashCode() => 0;

        /// <summary>
        /// Returns "None".
        /// </summary>
        /// <returns>"None".</returns>
        public override string ToString() => "None";

        /// <summary>
        /// Determines whether two <see cref="None"/> values are equal; they always are.
        /// </summary>
        /// <param name="left">The first value.</param>
        /// <param name="right">The second value.</param>
        /// <returns>Always true.</returns>
        public static bool operator ==(None left, None right) => true;

        /// <summary>
        /// Determines whether two <see cref="None"/> values are unequal; they never are.
        /// </summary>
        /// <param name="left">The first value.</param>
        /// <param name="right">The second value.</param>
        /// <returns>Always false.</returns>
        public static bool operator !=(None left, None right) => false;
    }
}
