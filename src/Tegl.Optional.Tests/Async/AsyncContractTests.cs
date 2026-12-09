using System;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Tegl.Optional.Async.Linq;

namespace Tegl.Optional.Async.Tests
{
    // Contracts that hold for every async combinator: factories are only invoked when their
    // result is needed, and a delegate returning a null task fails with a clear exception.
    [TestClass]
    public class AsyncContractTests
    {
        private static Func<TResult> Unexpected<TResult>() => () => throw new AssertFailedException("The factory must not be invoked.");

        private static Func<T, TResult> UnexpectedMapping<T, TResult>() => _ => throw new AssertFailedException("The mapping must not be invoked.");

        [TestMethod]
        public async Task Maybe_FactoriesAreLazy()
        {
            var some = Task.FromResult(Option.Some(1));
            var none = Task.FromResult(Option.None<int>());

            Assert.AreEqual(Option.Some(1), await Option.Some(1).OrAsync(Unexpected<Task<int>>()).ConfigureAwait(false));
            Assert.AreEqual(Option.Some(1), await some.OrAsync(Unexpected<int>()).ConfigureAwait(false));
            Assert.AreEqual(Option.Some(1), await Option.Some(1).ElseAsync(Unexpected<Task<Option<int>>>()).ConfigureAwait(false));
            Assert.AreEqual(Option.Some(1), await some.ElseAsync(Unexpected<Option<int>>()).ConfigureAwait(false));
            Assert.AreEqual(Option.Some<int, string>(1), await some.WithExceptionAsync<int, string>(Unexpected<string>()).ConfigureAwait(false));

            Assert.AreEqual(Option.None<string>(), await Option.None<int>().MapAsync(UnexpectedMapping<int, Task<string>>()).ConfigureAwait(false));
            Assert.AreEqual(Option.None<string>(), await none.MapAsync(UnexpectedMapping<int, string>()).ConfigureAwait(false));
            Assert.AreEqual(Option.None<string>(), await none.FlatMapAsync(UnexpectedMapping<int, Task<Option<string>>>()).ConfigureAwait(false));
            Assert.AreEqual(Option.None<int>(), await none.FilterAsync(UnexpectedMapping<int, Task<bool>>()).ConfigureAwait(false));
        }

        [TestMethod]
        public async Task Either_FactoriesAreLazy()
        {
            var some = Task.FromResult(Option.Some<int, string>(2));
            var none = Task.FromResult(Option.None<int, string>("ex"));

            Assert.AreEqual(Option.Some<int, string>(2), await Option.Some<int, string>(2).FilterAsync(v => Task.FromResult(v > 0), Unexpected<string>()).ConfigureAwait(false));
            Assert.AreEqual(Option.Some<int, string>(2), await some.FilterAsync(v => v > 0, Unexpected<string>()).ConfigureAwait(false));
            Assert.AreEqual(Option.Some<int, string>(2), await some.FilterAsync(v => Task.FromResult(v > 0), Unexpected<string>()).ConfigureAwait(false));
            Assert.AreEqual(Option.Some<int, string>(1), await some.FlatMapAsync(v => Option.Some(v / 2), Unexpected<string>()).ConfigureAwait(false));
            Assert.AreEqual(Option.Some<int, string>(1), await some.FlatMapAsync(v => Task.FromResult(Option.Some(v / 2)), Unexpected<string>()).ConfigureAwait(false));
            Assert.AreEqual(Option.Some<int, string>(1), await Option.Some<int, string>(2).FlatMapAsync(v => Task.FromResult(Option.Some(v / 2)), Unexpected<string>()).ConfigureAwait(false));
            Assert.AreEqual(Option.Some<string?, string>("a"), await Task.FromResult(Option.Some<string?, string>("a")).NotNullAsync(Unexpected<string>()).ConfigureAwait(false));
            Assert.AreEqual(Option.Some<int, string>(2), await some.OrAsync(Unexpected<int>()).ConfigureAwait(false));
            Assert.AreEqual(Option.Some<int, string>(2), await some.ElseAsync(Unexpected<Option<int, string>>()).ConfigureAwait(false));

            // On None, the original exceptional value is kept and neither the mapping nor the factory runs.
            Assert.AreEqual(Option.None<int, string>("ex"), await none.FilterAsync(UnexpectedMapping<int, bool>(), Unexpected<string>()).ConfigureAwait(false));
            Assert.AreEqual(Option.None<int, string>("ex"), await none.FlatMapAsync(UnexpectedMapping<int, Option<int>>(), Unexpected<string>()).ConfigureAwait(false));
            Assert.AreEqual(Option.None<int, string>("ex"), await none.FlatMapAsync(UnexpectedMapping<int, Task<Option<int>>>(), Unexpected<string>()).ConfigureAwait(false));
            Assert.AreEqual(Option.None<int, string>("ex"), await none.MapAsync(UnexpectedMapping<int, Task<int>>()).ConfigureAwait(false));
            Assert.AreEqual(Option.Some<int, int>(2), await some.MapExceptionAsync(UnexpectedMapping<string, Task<int>>()).ConfigureAwait(false));
        }

        [TestMethod]
        public async Task Either_FactoriesAreUsedWhenNeeded()
        {
            var odd = Task.FromResult(Option.Some<int, string>(3));
            Assert.AreEqual(Option.None<int, string>("odd"), await odd.FilterAsync(v => v % 2 == 0, () => "odd").ConfigureAwait(false));
            Assert.AreEqual(Option.None<int, string>("odd"), await odd.FlatMapAsync(v => v % 2 == 0 ? Option.Some(v / 2) : Option.None<int>(), () => "odd").ConfigureAwait(false));
            Assert.AreEqual(Option.None<int, string>("odd"), await odd.FlatMapAsync(v => Task.FromResult(Option.None<int>()), () => "odd").ConfigureAwait(false));
            Assert.AreEqual(Option.None<string?, string>("null"), await Task.FromResult(Option.Some<string?, string>(null)).NotNullAsync(() => "null").ConfigureAwait(false));
            Assert.AreEqual(Option.None<int, string>("odd"), await odd.FilterAsync(v => Task.FromResult(v % 2 == 0), "odd").ConfigureAwait(false));
            Assert.AreEqual(Option.None<int, string>("odd"), await odd.FlatMapAsync(v => Task.FromResult(Option.None<int>()), "odd").ConfigureAwait(false));
        }

        [TestMethod]
        public async Task Maybe_NullTaskFromDelegateThrows()
        {
            var some = Option.Some(1);
            var none = Option.None<int>();
            Func<int, Task<string>> map = _ => null!;
            Func<int, Task<Option<string>>> flatMap = _ => null!;
            Func<int, Task<Option<string, string>>> flatMapEither = _ => null!;
            Func<int, Task<bool>> filter = _ => null!;
            Func<Task<int>> or = () => null!;
            Func<Task<Option<int>>> @else = () => null!;

            await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => some.MapAsync(map)).ConfigureAwait(false);
            await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => some.FlatMapAsync(flatMap)).ConfigureAwait(false);
            await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => some.FlatMapAsync(flatMapEither)).ConfigureAwait(false);
            await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => some.FilterAsync(filter)).ConfigureAwait(false);
            await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => none.OrAsync(or)).ConfigureAwait(false);
            await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => none.ElseAsync(@else)).ConfigureAwait(false);
        }

        [TestMethod]
        public async Task Either_NullTaskFromDelegateThrows()
        {
            var some = Option.Some<int, string>(1);
            var none = Option.None<int, string>("ex");
            Func<int, Task<string>> map = _ => null!;
            Func<string, Task<string>> mapException = _ => null!;
            Func<int, Task<Option<string, string>>> flatMap = _ => null!;
            Func<int, Task<Option<string>>> flatMapMaybe = _ => null!;
            Func<int, Task<bool>> filter = _ => null!;
            Func<Task<int>> or = () => null!;
            Func<Task<Option<int, string>>> @else = () => null!;

            await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => some.MapAsync(map)).ConfigureAwait(false);
            await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => none.MapExceptionAsync(mapException)).ConfigureAwait(false);
            await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => some.FlatMapAsync(flatMap)).ConfigureAwait(false);
            await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => some.FlatMapAsync(flatMapMaybe, "ex")).ConfigureAwait(false);
            await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => some.FilterAsync(filter, "ex")).ConfigureAwait(false);
            await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => none.OrAsync(or)).ConfigureAwait(false);
            await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => none.ElseAsync(@else)).ConfigureAwait(false);
        }

        [TestMethod]
        public async Task Linq_SelectManyWithoutResultSelector()
        {
            Assert.AreEqual(Option.Some(2), await Task.FromResult(Option.Some(4)).SelectMany(v => Task.FromResult(Option.Some(v / 2))).ConfigureAwait(false));
            Assert.AreEqual(Option.None<int>(), await Task.FromResult(Option.None<int>()).SelectMany(v => Task.FromResult(Option.Some(v / 2))).ConfigureAwait(false));
            Assert.AreEqual(Option.Some<int, string>(2), await Task.FromResult(Option.Some<int, string>(4)).SelectMany(v => Task.FromResult(Option.Some<int, string>(v / 2))).ConfigureAwait(false));
            Assert.AreEqual(Option.None<int, string>("ex"), await Task.FromResult(Option.None<int, string>("ex")).SelectMany(v => Task.FromResult(Option.Some<int, string>(v / 2))).ConfigureAwait(false));
            Assert.AreEqual(Option.Some<int, string>(8), await Task.FromResult(Option.Some<int, string>(4)).Select(v => v * 2).ConfigureAwait(false));
        }
    }
}
