using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Tegl.Optional.Async.Linq;

namespace Tegl.Optional.Async.Tests
{
    [TestClass]
    public class AsyncEitherTests
    {
        [TestMethod]
        public async Task AsyncEither_MapAsync()
        {
            Task<int> Twice(int v) => Task.FromResult(v * 2);
            Assert.AreEqual(Option.Some<int, string>(4), await Option.Some<int, string>(2).MapAsync(Twice).ConfigureAwait(false));
            Assert.AreEqual(Option.None<int, string>("ex"), await Option.None<int, string>("ex").MapAsync(Twice).ConfigureAwait(false));
            Assert.AreEqual(Option.Some<int, string>(4), await Task.FromResult(Option.Some<int, string>(2)).MapAsync(v => v * 2).ConfigureAwait(false));
            Assert.AreEqual(Option.Some<int, string>(4), await Task.FromResult(Option.Some<int, string>(2)).MapAsync(Twice).ConfigureAwait(false));
            Assert.AreEqual(Option.None<int, string>("ex"), await Task.FromResult(Option.None<int, string>("ex")).MapAsync(Twice).ConfigureAwait(false));
        }

        [TestMethod]
        public async Task AsyncEither_FlatMapAsync_ExceptionFactoryIsLazy()
        {
            var calls = 0;
            string Factory() => $"error {++calls}";
            Task<Option<int>> Half(int v) => Task.FromResult(v % 2 == 0 ? Option.Some(v / 2) : Option.None<int>());

            Assert.AreEqual(Option.Some<int, string>(1), await Option.Some<int, string>(2).FlatMapAsync(Half, Factory).ConfigureAwait(false));
            Assert.AreEqual(Option.Some<int, string>(1), await Task.FromResult(Option.Some<int, string>(2)).FlatMapAsync(Half, Factory).ConfigureAwait(false));
            Assert.AreEqual(0, calls);

            Assert.AreEqual(Option.None<int, string>("error 1"), await Option.Some<int, string>(3).FlatMapAsync(Half, Factory).ConfigureAwait(false));
            Assert.AreEqual(1, calls);
        }

        [TestMethod]
        public async Task AsyncEither_MapExceptionAsync()
        {
            Task<int> Length(string e) => Task.FromResult(e.Length);
            Assert.AreEqual(Option.None<int, int>(2), await Option.None<int, string>("ex").MapExceptionAsync(Length).ConfigureAwait(false));
            Assert.AreEqual(Option.Some<int, int>(1), await Option.Some<int, string>(1).MapExceptionAsync(Length).ConfigureAwait(false));
            Assert.AreEqual(Option.None<int, int>(2), await Task.FromResult(Option.None<int, string>("ex")).MapExceptionAsync(e => e.Length).ConfigureAwait(false));
            Assert.AreEqual(Option.None<int, int>(2), await Task.FromResult(Option.None<int, string>("ex")).MapExceptionAsync(Length).ConfigureAwait(false));
        }

        [TestMethod]
        public async Task AsyncEither_FlatMapAsync()
        {
            Task<Option<int, string>> Half(int v) => Task.FromResult(v % 2 == 0 ? Option.Some<int, string>(v / 2) : Option.None<int, string>("odd"));
            Task<Option<int>> HalfMaybe(int v) => Task.FromResult(v % 2 == 0 ? Option.Some(v / 2) : Option.None<int>());

            Assert.AreEqual(Option.Some<int, string>(1), await Option.Some<int, string>(2).FlatMapAsync(Half).ConfigureAwait(false));
            Assert.AreEqual(Option.None<int, string>("odd"), await Option.Some<int, string>(3).FlatMapAsync(Half).ConfigureAwait(false));
            Assert.AreEqual(Option.None<int, string>("ex"), await Option.None<int, string>("ex").FlatMapAsync(Half).ConfigureAwait(false));
            Assert.AreEqual(Option.None<int, string>("odd"), await Option.Some<int, string>(3).FlatMapAsync(HalfMaybe, "odd").ConfigureAwait(false));
            Assert.AreEqual(Option.None<int, string>("odd"), await Option.Some<int, string>(3).FlatMapAsync(HalfMaybe, () => "odd").ConfigureAwait(false));
            Assert.AreEqual(Option.Some<int, string>(1), await Task.FromResult(Option.Some<int, string>(2)).FlatMapAsync(Half).ConfigureAwait(false));
            Assert.AreEqual(Option.Some<int, string>(1), await Task.FromResult(Option.Some<int, string>(2)).FlatMapAsync(v => Option.Some<int, string>(v / 2)).ConfigureAwait(false));
            Assert.AreEqual(Option.None<int, string>("odd"), await Task.FromResult(Option.Some<int, string>(3)).FlatMapAsync(HalfMaybe, "odd").ConfigureAwait(false));
        }

        [TestMethod]
        public async Task AsyncEither_FilterAsync()
        {
            Task<bool> IsEven(int v) => Task.FromResult(v % 2 == 0);
            Assert.AreEqual(Option.Some<int, string>(2), await Option.Some<int, string>(2).FilterAsync(IsEven, "odd").ConfigureAwait(false));
            Assert.AreEqual(Option.None<int, string>("odd"), await Option.Some<int, string>(3).FilterAsync(IsEven, "odd").ConfigureAwait(false));
            Assert.AreEqual(Option.None<int, string>("odd"), await Option.Some<int, string>(3).FilterAsync(IsEven, () => "odd").ConfigureAwait(false));
            Assert.AreEqual(Option.None<int, string>("ex"), await Option.None<int, string>("ex").FilterAsync(IsEven, "odd").ConfigureAwait(false));
            Assert.AreEqual(Option.None<int, string>("odd"), await Task.FromResult(Option.Some<int, string>(3)).FilterAsync(v => v % 2 == 0, "odd").ConfigureAwait(false));
            Assert.AreEqual(Option.None<int, string>("odd"), await Task.FromResult(Option.Some<int, string>(3)).FilterAsync(IsEven, () => "odd").ConfigureAwait(false));
        }

        [TestMethod]
        public async Task AsyncEither_NotNullAsync()
        {
            Assert.AreEqual(Option.Some<string?, string>("a"), await Task.FromResult(Option.Some<string?, string>("a")).NotNullAsync("null").ConfigureAwait(false));
            Assert.AreEqual(Option.None<string?, string>("null"), await Task.FromResult(Option.Some<string?, string>(null)).NotNullAsync("null").ConfigureAwait(false));
            Assert.AreEqual(Option.None<string?, string>("null"), await Task.FromResult(Option.Some<string?, string>(null)).NotNullAsync(() => "null").ConfigureAwait(false));
            Assert.AreEqual(Option.None<string?, string>("ex"), await Task.FromResult(Option.None<string?, string>("ex")).NotNullAsync("null").ConfigureAwait(false));
        }

        [TestMethod]
        public async Task AsyncEither_OrAsync()
        {
            Task<int> Alternative() => Task.FromResult(-1);
            Assert.AreEqual(Option.Some<int, string>(1), await Option.Some<int, string>(1).OrAsync(Alternative).ConfigureAwait(false));
            Assert.AreEqual(Option.Some<int, string>(-1), await Option.None<int, string>("ex").OrAsync(Alternative).ConfigureAwait(false));
            Assert.AreEqual(Option.Some<int, string>(-1), await Task.FromResult(Option.None<int, string>("ex")).OrAsync(() => -1).ConfigureAwait(false));
            Assert.AreEqual(Option.Some<int, string>(-1), await Task.FromResult(Option.None<int, string>("ex")).OrAsync(Alternative).ConfigureAwait(false));
        }

        [TestMethod]
        public async Task AsyncEither_ElseAsync()
        {
            Task<Option<int, string>> Alternative() => Task.FromResult(Option.Some<int, string>(-1));
            Assert.AreEqual(Option.Some<int, string>(1), await Option.Some<int, string>(1).ElseAsync(Alternative).ConfigureAwait(false));
            Assert.AreEqual(Option.Some<int, string>(-1), await Option.None<int, string>("ex").ElseAsync(Alternative).ConfigureAwait(false));
            Assert.AreEqual(Option.None<int, string>("other"), await Task.FromResult(Option.None<int, string>("ex")).ElseAsync(() => Option.None<int, string>("other")).ConfigureAwait(false));
            Assert.AreEqual(Option.Some<int, string>(-1), await Task.FromResult(Option.None<int, string>("ex")).ElseAsync(Alternative).ConfigureAwait(false));
        }

        [TestMethod]
        public async Task AsyncEither_FlattenAsync()
        {
            var nested = Option.Some<Option<int, string>, string>(Option.Some<int, string>(1));
            var innerNone = Option.Some<Option<int, string>, string>(Option.None<int, string>("inner"));
            var outerNone = Option.None<Option<int, string>, string>("outer");
            Assert.AreEqual(Option.Some<int, string>(1), await Task.FromResult(nested).FlattenAsync().ConfigureAwait(false));
            Assert.AreEqual(Option.None<int, string>("inner"), await Task.FromResult(innerNone).FlattenAsync().ConfigureAwait(false));
            Assert.AreEqual(Option.None<int, string>("outer"), await Task.FromResult(outerNone).FlattenAsync().ConfigureAwait(false));
        }

        [TestMethod]
        public async Task AsyncEither_WithoutExceptionAsync()
        {
            Assert.AreEqual(Option.Some(1), await Task.FromResult(Option.Some<int, string>(1)).WithoutExceptionAsync().ConfigureAwait(false));
            Assert.AreEqual(Option.None<int>(), await Task.FromResult(Option.None<int, string>("ex")).WithoutExceptionAsync().ConfigureAwait(false));
        }

        [TestMethod]
        public async Task AsyncEither_Linq()
        {
            var result = await (
                from x in Task.FromResult(Option.Some<int, string>(2))
                from y in Task.FromResult(Option.Some<int, string>(3))
                select x * y).ConfigureAwait(false);
            Assert.AreEqual(Option.Some<int, string>(6), result);

            var failed = await (
                from x in Task.FromResult(Option.Some<int, string>(2))
                from y in Task.FromResult(Option.None<int, string>("ex"))
                select x * y).ConfigureAwait(false);
            Assert.AreEqual(Option.None<int, string>("ex"), failed);
        }
    }
}
