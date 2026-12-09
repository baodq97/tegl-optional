using System.Threading;

namespace Tegl.Optional.Async.Tests
{
    // Creates the tasks a test passes to the library: already completed (the synchronous fast paths), or, in pending
    // mode, pending until the call under test has returned (the async paths). Tasks created after that point, by
    // delegates the library runs later, are completed, so nothing waits forever.
    internal sealed class TaskSource
    {
        private readonly Lock gate = new();
        private readonly List<Action> releases = [];
        private bool released;

        public TaskSource(bool pending) => Pending = pending;

        public bool Pending { get; }

        // Calls `call`, then completes every pending task it created.
        public Task Start(Func<Task> call)
        {
            lock (gate)
            {
                released = false;
            }

            var task = call();

            Action[] toRelease;
            lock (gate)
            {
                released = true;
                toRelease = [.. releases];
                releases.Clear();
            }

            foreach (var release in toRelease)
            {
                release();
            }
            return task;
        }

        public Task<T> Of<T>(T value) => Pend<T>(source => source.SetResult(value)) ?? Task.FromResult(value);

        // Faulted with `fault`, or canceled when `fault` is null.
        public Task<T> Failed<T>(Exception? fault) =>
            Pend<T>(source => Fail(source, fault))
            ?? (fault is null ? Task.FromCanceled<T>(new CancellationToken(canceled: true)) : Task.FromException<T>(fault));

        private Task<T>? Pend<T>(Action<TaskCompletionSource<T>> complete)
        {
            if (!Pending) return null;
            lock (gate)
            {
                if (released) return null;
                var source = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
                releases.Add(() => complete(source));
                return source.Task;
            }
        }

        private static void Fail<T>(TaskCompletionSource<T> source, Exception? fault)
        {
            if (fault is null)
            {
                source.SetCanceled();
            }
            else
            {
                source.SetException(fault);
            }
        }
    }
}
