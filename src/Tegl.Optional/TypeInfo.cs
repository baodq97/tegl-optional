namespace Tegl.Optional
{
    /// <summary>
    /// Cached per-type facts. <see cref="CanBeNull"/> lets the union members skip
    /// <c>value != null</c> for non-nullable value types: in unoptimized (Tier-0) JIT code
    /// that comparison boxes the value.
    /// </summary>
    internal static class TypeInfo<T>
    {
        public static readonly bool CanBeNull = default(T) == null;
    }
}
