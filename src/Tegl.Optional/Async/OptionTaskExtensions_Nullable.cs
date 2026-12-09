namespace Tegl.Optional.Async
{
    public static partial class OptionTaskExtensions
    {
        // Awaited nullable to option, e.g. an EF Core lookup: `await db.Users.FindAsync(id).SomeNotNullAsync()`.
        // The async counterparts of SomeNotNull (reference types) and ToOption (nullable value types). They are named
        // *Async on purpose: SomeNotNull on a task would bind to SomeNotNull<T>(this T?) and wrap the task itself.

        /// <summary>
        /// Awaits a value and wraps it in an optional, which is empty if the value is <see langword="null"/>.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="task">A task producing the value.</param>
        /// <returns>A task producing an optional containing the value, or an empty optional.</returns>
        public static Task<Option<T>> SomeNotNullAsync<T>(this Task<T?> task)
            where T : class
        {
            ArgumentNullException.ThrowIfNull(task);
            return TaskGuard.TryGetResult(task, out var value) ? CompletedTask.From(value.SomeNotNull()) : Core(task);

            static async Task<Option<T>> Core(Task<T?> task) => (await task.ConfigureAwait(false)).SomeNotNull();
        }

        /// <summary>
        /// Awaits a value and wraps it in an optional, which holds the specified exceptional value if the value is <see langword="null"/>.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <param name="task">A task producing the value.</param>
        /// <param name="exception">The exceptional value if the value is <see langword="null"/>.</param>
        /// <returns>A task producing an optional containing the value or the exceptional value.</returns>
        public static Task<Option<T, TException>> SomeNotNullAsync<T, TException>(this Task<T?> task, TException exception)
            where T : class
        {
            ArgumentNullException.ThrowIfNull(task);
            return TaskGuard.TryGetResult(task, out var value) ? Task.FromResult(value.SomeNotNull(exception)) : Core(task, exception);

            static async Task<Option<T, TException>> Core(Task<T?> task, TException exception) => (await task.ConfigureAwait(false)).SomeNotNull(exception);
        }

        /// <summary>
        /// Awaits a value and wraps it in an optional, which is empty if the value is <see langword="null"/>.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="task">A task producing the value.</param>
        /// <returns>A task producing an optional containing the value, or an empty optional.</returns>
        public static Task<Option<T>> SomeNotNullAsync<T>(this ValueTask<T?> task)
            where T : class
        {
            return task.IsCompletedSuccessfully ? CompletedTask.From(task.Result.SomeNotNull()) : Core(task);

            static async Task<Option<T>> Core(ValueTask<T?> task) => (await task.ConfigureAwait(false)).SomeNotNull();
        }

        /// <summary>
        /// Awaits a value and wraps it in an optional, which holds the specified exceptional value if the value is <see langword="null"/>.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <param name="task">A task producing the value.</param>
        /// <param name="exception">The exceptional value if the value is <see langword="null"/>.</param>
        /// <returns>A task producing an optional containing the value or the exceptional value.</returns>
        public static Task<Option<T, TException>> SomeNotNullAsync<T, TException>(this ValueTask<T?> task, TException exception)
            where T : class
        {
            return task.IsCompletedSuccessfully ? Task.FromResult(task.Result.SomeNotNull(exception)) : Core(task, exception);

            static async Task<Option<T, TException>> Core(ValueTask<T?> task, TException exception) => (await task.ConfigureAwait(false)).SomeNotNull(exception);
        }

        /// <summary>
        /// Awaits a nullable value and converts it to an optional, which is empty if the value is <see langword="null"/>.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="task">A task producing the nullable value.</param>
        /// <returns>A task producing an optional containing the value, or an empty optional.</returns>
        public static Task<Option<T>> ToOptionAsync<T>(this Task<T?> task)
            where T : struct
        {
            ArgumentNullException.ThrowIfNull(task);
            return TaskGuard.TryGetResult(task, out var value) ? CompletedTask.From(value.ToOption()) : Core(task);

            static async Task<Option<T>> Core(Task<T?> task) => (await task.ConfigureAwait(false)).ToOption();
        }

        /// <summary>
        /// Awaits a nullable value and converts it to an optional, which holds the specified exceptional value if the value is <see langword="null"/>.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <param name="task">A task producing the nullable value.</param>
        /// <param name="exception">The exceptional value if the value is <see langword="null"/>.</param>
        /// <returns>A task producing an optional containing the value or the exceptional value.</returns>
        public static Task<Option<T, TException>> ToOptionAsync<T, TException>(this Task<T?> task, TException exception)
            where T : struct
        {
            ArgumentNullException.ThrowIfNull(task);
            return TaskGuard.TryGetResult(task, out var value) ? Task.FromResult(value.ToOption(exception)) : Core(task, exception);

            static async Task<Option<T, TException>> Core(Task<T?> task, TException exception) => (await task.ConfigureAwait(false)).ToOption(exception);
        }

        /// <summary>
        /// Awaits a nullable value and converts it to an optional, which is empty if the value is <see langword="null"/>.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="task">A task producing the nullable value.</param>
        /// <returns>A task producing an optional containing the value, or an empty optional.</returns>
        public static Task<Option<T>> ToOptionAsync<T>(this ValueTask<T?> task)
            where T : struct
        {
            return task.IsCompletedSuccessfully ? CompletedTask.From(task.Result.ToOption()) : Core(task);

            static async Task<Option<T>> Core(ValueTask<T?> task) => (await task.ConfigureAwait(false)).ToOption();
        }

        /// <summary>
        /// Awaits a nullable value and converts it to an optional, which holds the specified exceptional value if the value is <see langword="null"/>.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <typeparam name="TException">The type of the exceptional value.</typeparam>
        /// <param name="task">A task producing the nullable value.</param>
        /// <param name="exception">The exceptional value if the value is <see langword="null"/>.</param>
        /// <returns>A task producing an optional containing the value or the exceptional value.</returns>
        public static Task<Option<T, TException>> ToOptionAsync<T, TException>(this ValueTask<T?> task, TException exception)
            where T : struct
        {
            return task.IsCompletedSuccessfully ? Task.FromResult(task.Result.ToOption(exception)) : Core(task, exception);

            static async Task<Option<T, TException>> Core(ValueTask<T?> task, TException exception) => (await task.ConfigureAwait(false)).ToOption(exception);
        }
    }
}
