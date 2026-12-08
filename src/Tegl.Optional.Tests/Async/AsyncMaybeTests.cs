using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Tegl.Optional.Unsafe;

namespace Tegl.Optional.Async.Tests
{
    [TestClass]
    public class AsyncMaybeTests
    {
        [TestMethod]
        public async Task AsyncMaybe_CanMapAsync()
        {
            var value = 999;
            string Mapping(int v) => v.ToString(CultureInfo.InvariantCulture);
            Task<string> AsyncMapping(int v) => Task.FromResult(Mapping(v));

            var option = value.Some();
            var optionTask = Task.FromResult(option);

            var resultOption1 = await option.MapAsync(AsyncMapping).ConfigureAwait(false);
            var resultOption2 = await optionTask.MapAsync(Mapping).ConfigureAwait(false);
            var resultOption3 = await optionTask.MapAsync(AsyncMapping).ConfigureAwait(false);

            Assert.IsTrue(resultOption1.HasValue);
            Assert.AreEqual(Mapping(value), resultOption1.ValueOrFailure());
            Assert.IsTrue(resultOption2.HasValue);
            Assert.AreEqual(Mapping(value), resultOption2.ValueOrFailure());
            Assert.IsTrue(resultOption3.HasValue);
            Assert.AreEqual(Mapping(value), resultOption3.ValueOrFailure());
        }

        [TestMethod]
        public async Task AsyncMaybe_MapAsyncCanCaptureContext()
        {
            var ctx = new TestSynchronizationContext();
            SynchronizationContext.SetSynchronizationContext(ctx);

            var resultOption = await ValueGenerator.DelayedSome(0)
                .MapAsync(v => v, executeOnCapturedContext: true)
                .MapAsync(v => v, executeOnCapturedContext: true)
                .MapAsync(v => v, executeOnCapturedContext: true)
                .ConfigureAwait(false);

            Assert.AreEqual(3, ctx.Called);
        }

        [TestMethod]
        public async Task AsyncMaybe_MapAsyncCanIgnoreContext()
        {
            var ctx = new TestSynchronizationContext();
            SynchronizationContext.SetSynchronizationContext(ctx);

            var resultOption = await ValueGenerator.DelayedSome(0)
                .MapAsync(v => v, executeOnCapturedContext: false)
                .MapAsync(v => v, executeOnCapturedContext: false)
                .MapAsync(v => v, executeOnCapturedContext: false)
                .ConfigureAwait(false);

            Assert.AreEqual(0, ctx.Called);
        }

        [TestMethod]
        public async Task AsyncMaybe_MapAsyncCanCaptureAndIgnoreContext()
        {
            var ctx = new TestSynchronizationContext();
            SynchronizationContext.SetSynchronizationContext(ctx);

            var resultOption = await ValueGenerator.DelayedSome(0)
                .MapAsync(v => v, executeOnCapturedContext: false)
                .MapAsync(v => v, executeOnCapturedContext: true)
                .MapAsync(v => v, executeOnCapturedContext: false)
                .ConfigureAwait(false);

            Assert.AreEqual(1, ctx.Called);
        }

        [TestMethod]
        public void AsyncMaybe_FlatMapAsync()
        {
            Assert.Inconclusive();
        }

        [TestMethod]
        public void AsyncMaybe_FilterAsync()
        {
            Assert.Inconclusive();
        }

        [TestMethod]
        public void AsyncMaybe_NotNullAsync()
        {
            Assert.Inconclusive();
        }

        [TestMethod]
        public void AsyncMaybe_OrAsync()
        {
            Assert.Inconclusive();
        }

        [TestMethod]
        public void AsyncMaybe_ElseAsync()
        {
            Assert.Inconclusive();
        }

        [TestMethod]
        public void AsyncMaybe_FlattenAsync()
        {
            Assert.Inconclusive();
        }

        [TestMethod]
        public void AsyncMaybe_WithExceptionAsync()
        {
            Assert.Inconclusive();
        }

        [TestMethod]
        public void AsyncMaybe_Linq()
        {
            Assert.Inconclusive();
        }
    }
}
