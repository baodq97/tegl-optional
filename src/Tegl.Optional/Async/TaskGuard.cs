using System;
using System.Threading.Tasks;

namespace Tegl.Optional.Async
{
    /// <summary>
    /// Validates the tasks returned by user delegates, so every async combinator reports a null task the same way.
    /// </summary>
    internal static class TaskGuard
    {
        public static void ThrowIfNull(Task? task, string delegateName)
        {
            if (task == null) throw NullTask(delegateName);
        }

        public static Task<T> NotNull<T>(Task<T>? task, string delegateName) => task ?? throw NullTask(delegateName);

        private static InvalidOperationException NullTask(string delegateName) =>
            new InvalidOperationException($"{delegateName} must not return a null task.");
    }
}
