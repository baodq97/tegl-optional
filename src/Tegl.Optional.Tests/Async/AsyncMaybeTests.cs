using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Tegl.Optional.Async.Linq;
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
        public async Task AsyncMaybe_FlatMapAsync()
        {
            var some = Option.Some(2);
            var none = Option.None<int>();
            Task<Option<int>> Half(int v) => Task.FromResult(v % 2 == 0 ? Option.Some(v / 2) : Option.None<int>());
            Option<int> HalfSync(int v) => v % 2 == 0 ? Option.Some(v / 2) : Option.None<int>();
            Task<Option<int, string>> HalfEither(int v) => Task.FromResult(Option.Some<int, string>(v / 2));

            Assert.AreEqual(Option.Some(1), await some.FlatMapAsync(Half).ConfigureAwait(false));
            Assert.AreEqual(Option.None<int>(), await none.FlatMapAsync(Half).ConfigureAwait(false));
            Assert.AreEqual(Option.Some(1), await Task.FromResult(some).FlatMapAsync(HalfSync).ConfigureAwait(false));
            Assert.AreEqual(Option.Some(1), await Task.FromResult(some).FlatMapAsync(Half).ConfigureAwait(false));
            Assert.AreEqual(Option.None<int>(), await Task.FromResult(Option.Some(3)).FlatMapAsync(Half).ConfigureAwait(false));
            // Like FlatMap, flattening into an Option<T, TException> on a plain Option<T> drops the exceptional value.
            Assert.AreEqual(Option.Some(1), await some.FlatMapAsync(HalfEither).ConfigureAwait(false));
            Assert.AreEqual(Option.None<int>(), await some.FlatMapAsync(_ => Task.FromResult(Option.None<int, string>("ex"))).ConfigureAwait(false));
        }

        [TestMethod]
        public async Task AsyncMaybe_FilterAsync()
        {
            var some = Option.Some(2);
            Task<bool> IsEven(int v) => Task.FromResult(v % 2 == 0);
            bool IsOdd(int v) => v % 2 != 0;

            Assert.AreEqual(some, await some.FilterAsync(IsEven).ConfigureAwait(false));
            Assert.AreEqual(Option.None<int>(), await Option.Some(3).FilterAsync(IsEven).ConfigureAwait(false));
            Assert.AreEqual(Option.None<int>(), await Option.None<int>().FilterAsync(IsEven).ConfigureAwait(false));
            Assert.AreEqual(Option.None<int>(), await Task.FromResult(some).FilterAsync(IsOdd).ConfigureAwait(false));
            Assert.AreEqual(some, await Task.FromResult(some).FilterAsync(IsEven).ConfigureAwait(false));
        }

        [TestMethod]
        public async Task AsyncMaybe_NotNullAsync()
        {
            Assert.AreEqual(Option.Some<string?>("a"), await Task.FromResult(Option.Some<string?>("a")).NotNullAsync().ConfigureAwait(false));
            Assert.AreEqual(Option.None<string?>(), await Task.FromResult(Option.Some<string?>(null)).NotNullAsync().ConfigureAwait(false));
            Assert.AreEqual(Option.None<string?>(), await Task.FromResult(Option.None<string?>()).NotNullAsync().ConfigureAwait(false));
        }

        [TestMethod]
        public async Task AsyncMaybe_OrAsync()
        {
            Task<int> Alternative() => Task.FromResult(-1);
            Assert.AreEqual(Option.Some(1), await Option.Some(1).OrAsync(Alternative).ConfigureAwait(false));
            Assert.AreEqual(Option.Some(-1), await Option.None<int>().OrAsync(Alternative).ConfigureAwait(false));
            Assert.AreEqual(Option.Some(-1), await Task.FromResult(Option.None<int>()).OrAsync(() => -1).ConfigureAwait(false));
            Assert.AreEqual(Option.Some(-1), await Task.FromResult(Option.None<int>()).OrAsync(Alternative).ConfigureAwait(false));
            Assert.AreEqual(Option.Some(1), await Task.FromResult(Option.Some(1)).OrAsync(Alternative).ConfigureAwait(false));
        }

        [TestMethod]
        public async Task AsyncMaybe_ElseAsync()
        {
            Task<Option<int>> Alternative() => Task.FromResult(Option.Some(-1));
            Assert.AreEqual(Option.Some(1), await Option.Some(1).ElseAsync(Alternative).ConfigureAwait(false));
            Assert.AreEqual(Option.Some(-1), await Option.None<int>().ElseAsync(Alternative).ConfigureAwait(false));
            Assert.AreEqual(Option.None<int>(), await Task.FromResult(Option.None<int>()).ElseAsync(() => Option.None<int>()).ConfigureAwait(false));
            Assert.AreEqual(Option.Some(-1), await Task.FromResult(Option.None<int>()).ElseAsync(Alternative).ConfigureAwait(false));
        }

        [TestMethod]
        public async Task AsyncMaybe_FlattenAsync()
        {
            Assert.AreEqual(Option.Some(1), await Task.FromResult(Option.Some(Option.Some(1))).FlattenAsync().ConfigureAwait(false));
            Assert.AreEqual(Option.None<int>(), await Task.FromResult(Option.Some(Option.None<int>())).FlattenAsync().ConfigureAwait(false));
            Assert.AreEqual(Option.None<int>(), await Task.FromResult(Option.None<Option<int>>()).FlattenAsync().ConfigureAwait(false));
        }

        [TestMethod]
        public async Task AsyncMaybe_WithExceptionAsync()
        {
            Assert.AreEqual(Option.Some<int, string>(1), await Task.FromResult(Option.Some(1)).WithExceptionAsync("ex").ConfigureAwait(false));
            Assert.AreEqual(Option.None<int, string>("ex"), await Task.FromResult(Option.None<int>()).WithExceptionAsync("ex").ConfigureAwait(false));
            Assert.AreEqual(Option.None<int, string>("ex"), await Task.FromResult(Option.None<int>()).WithExceptionAsync(() => "ex").ConfigureAwait(false));
        }

        [TestMethod]
        public async Task AsyncMaybe_Linq()
        {
            var result = await (
                from x in Task.FromResult(Option.Some(2))
                from y in Task.FromResult(Option.Some(3))
                where x < y
                select x * y).ConfigureAwait(false);
            Assert.AreEqual(Option.Some(6), result);

            var empty = await (
                from x in Task.FromResult(Option.Some(2))
                from y in Task.FromResult(Option.None<int>())
                select x * y).ConfigureAwait(false);
            Assert.AreEqual(Option.None<int>(), empty);
        }
    }
}
