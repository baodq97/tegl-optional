using System.Threading;

namespace Tegl.Optional.Async.Tests
{
    internal sealed class TestSynchronizationContext : SynchronizationContext
    {
        private int called;

        public int Called => called;

        public override void Post(SendOrPostCallback d, object? state)
        {
            Interlocked.Increment(ref called);
            base.Post(d, state);
        }

        public override void Send(SendOrPostCallback d, object? state)
        {
            Interlocked.Increment(ref called);
            base.Send(d, state);
        }
    }
}
