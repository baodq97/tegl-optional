using System.Diagnostics;

namespace Tegl.Optional.Tests
{
    internal static class Allocations
    {
        // Receives each result so the JIT cannot drop the measured work. A long passed to
        // GC.KeepAlive(object) would be boxed, which is itself an allocation.
        private static long sink;

        // Measures once the JIT has optimized the code: unoptimized (Tier-0) code may box temporarily,
        // so the action is repeated until it allocates nothing or the time limit is reached.
        public static long AllocatedBytes(Func<long> action)
        {
            var stopwatch = Stopwatch.StartNew();
            long allocated;
            do
            {
                var before = GC.GetAllocatedBytesForCurrentThread();
                sink += action();
                allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            }
            while (allocated != 0 && stopwatch.ElapsedMilliseconds < 5000);
            return allocated;
        }
    }
}
