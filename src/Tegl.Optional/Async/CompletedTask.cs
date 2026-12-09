namespace Tegl.Optional.Async
{
    /// <summary>
    /// Completed tasks for <see cref="Option{T}"/> results, with a cached task for None.
    /// </summary>
    internal static class CompletedTask
    {
        public static Task<Option<T>> From<T>(Option<T> option) => option.HasValue ? Task.FromResult(option) : CompletedTask<T>.None;
    }

    /// <summary>
    /// The cached completed task producing <see cref="Option{T}"/> None.
    /// </summary>
    /// <typeparam name="T">The type of the value.</typeparam>
    internal static class CompletedTask<T>
    {
        public static readonly Task<Option<T>> None = Task.FromResult(Option.None<T>());
    }
}
