using Tegl.Optional.Async;
using Tegl.Optional.Collections;
using Tegl.Optional.Linq;

namespace Tegl.Optional.Tests
{
    [TestClass]
    public class AllocationTests
    {
        private static readonly Func<int, int> Twice = x => x * 2;
        private static readonly Func<int, bool> Even = x => x % 2 == 0;
        private static readonly Func<int, Option<int>> Half = x => Option.Some(x / 2);
        private static readonly Func<int, Option<int, string>> CheckedHalf = x => Option.Some<int, string>(x / 2);
        private static readonly Func<int, int, int> Add = (x, y) => x + y;
        private static readonly Func<int, int, int, int> Add3 = (x, y, z) => x + y + z;
        private static readonly Func<int, int, int, int, int> Add4 = (w, x, y, z) => w + x + y + z;
        private static readonly Func<int, Option<int, string>> CheckedSome = x => Option.Some<int, string>(x);
        private static readonly Func<string, int> ErrorLength = x => x.Length; // must not allocate itself
        private static readonly Task<int> CompletedOne = Task.FromResult(1);
        private static readonly Task<bool> CompletedTrue = Task.FromResult(true);
        private static readonly Task<Option<int>> CompletedSomeTwo = Task.FromResult(Option.Some(2));
        private static readonly Func<int, Task<int>> TwiceAsync = _ => CompletedOne;
        private static readonly Func<int, Task<bool>> EvenAsync = _ => CompletedTrue;
        private static readonly Func<int, Task<Option<int>>> HalfAsync = _ => CompletedSomeTwo;
        private static readonly Func<int> Zero = () => 0;
        private static readonly Func<Option<int>> NoneFactory = Option.None<int>;
        private static readonly Func<string> OddFactory = () => "odd";
        private static readonly Func<Task<int>> ZeroAsync = () => CompletedOne;
        private static readonly Action<int> Ignore = _ => { };
        private static readonly Action Nothing = () => { };
        private static readonly Func<int, Task> IgnoreAsync = _ => Task.CompletedTask;
        private static readonly Func<Task> NothingAsync = () => Task.CompletedTask;
        private static readonly Task<string?> CompletedNullString = Task.FromResult<string?>(null);
        private static readonly Task<int?> CompletedNullInt = Task.FromResult<int?>(null);

        [TestMethod]
        public void Maybe_Combinators_DoNotAllocate()
        {
            Assert.AreEqual(0L, Allocations.AllocatedBytes(() =>
            {
                long sum = 0;
                for (var i = 0; i < 1000; i++)
                {
                    var option = i % 3 == 0 ? Option.None<int>() : Option.Some(i);
                    sum += option.Map(Twice).Filter(Even).FlatMap(Half).ValueOr(0);
                    sum += i.SomeWhen(Even).ValueOr(0) + i.NoneWhen(Even).ValueOr(0);
                    sum += option.Tap(Ignore).TapNone(Nothing).TryGetValue(out var tapped) ? tapped : 0;
                    foreach (var value in option)
                    {
                        sum += value;
                    }
                }
                return sum;
            }));
        }

        [TestMethod]
        public void Either_Combinators_DoNotAllocate()
        {
            Assert.AreEqual(0L, Allocations.AllocatedBytes(() =>
            {
                long sum = 0;
                for (var i = 0; i < 1000; i++)
                {
                    var option = i % 3 == 0 ? Option.None<int>() : Option.Some(i);
                    var either = option.WithException("error").Map(Twice).FlatMap(CheckedHalf).MapException(ErrorLength);
                    sum += either.ValueOr(0) + either.WithoutException().ValueOr(0);
                    sum += either.Tap(Ignore).TapException(Ignore).TryGetValue(out var tapped) ? tapped : 0;
                    sum += either.TryGetException(out var error) ? error : 0;
                    sum += i.NoneWhen(Even, "even").ValueOr(0);
                    foreach (var value in either)
                    {
                        sum += value;
                    }
                }
                return sum;
            }));
        }

        [TestMethod]
        public void Async_CompletedFastPaths_DoNotAllocate()
        {
            var none = Option.None<int>();
            var someTask = Task.FromResult(Option.Some(4));
            var noneTask = Task.FromResult(none);
            var eSomeTask = Task.FromResult(Option.Some<int, string>(4));
            (string Name, Func<Task> Call)[] cases =
            [
                ("Option.MapAsync None", () => none.MapAsync(TwiceAsync)),
                ("Option.FlatMapAsync None", () => none.FlatMapAsync(HalfAsync)),
                ("Option.FilterAsync None", () => none.FilterAsync(EvenAsync)),
                ("Option.FlatMapAsync Some", () => Option.Some(4).FlatMapAsync(HalfAsync)),
                ("Task.MapAsync None", () => noneTask.MapAsync(Twice)),
                ("Task.FlatMapAsync None", () => noneTask.FlatMapAsync(Half)),
                ("Task.FilterAsync kept", () => someTask.FilterAsync(Even)),
                ("Task.OrAsync Some", () => someTask.OrAsync(Zero)),
                ("Task.ElseAsync Some", () => someTask.ElseAsync(NoneFactory)),
                ("Either Task.FilterAsync kept", () => eSomeTask.FilterAsync(Even, OddFactory)),
                ("Either Task.OrAsync Some", () => eSomeTask.OrAsync(Zero)),
                ("Option.MatchAsync Some", () => Option.Some(4).MatchAsync(TwiceAsync, ZeroAsync)),
                ("Option.MatchAsync None", () => none.MatchAsync(TwiceAsync, ZeroAsync)),
                ("Task.MatchAsync(async) Some", () => someTask.MatchAsync(TwiceAsync, ZeroAsync)),
                ("Task.MatchAsync(action) Some", () => someTask.MatchAsync(Ignore, Nothing)),
                ("Task.MatchAsync(task) None", () => noneTask.MatchAsync(IgnoreAsync, NothingAsync)),
                ("Option.TapAsync None", () => none.TapAsync(IgnoreAsync)),
                ("Task.TapAsync(action) Some", () => someTask.TapAsync(Ignore)),
                ("Task.TapAsync(task) Some", () => someTask.TapAsync(IgnoreAsync)),
                ("Task.TapNoneAsync(task) None", () => noneTask.TapNoneAsync(NothingAsync)),
                ("Task.SomeNotNullAsync null", () => CompletedNullString.SomeNotNullAsync()),
                ("Task.ToOptionAsync null", () => CompletedNullInt.ToOptionAsync()),
            ];
            foreach (var (name, call) in cases)
            {
                Assert.AreEqual(0L, Allocations.AllocatedBytes(() => call().IsCompletedSuccessfully ? 1 : 0), name);
            }
        }

        [TestMethod]
        public void Catch_SuccessPath_DoesNotAllocate()
        {
            Assert.AreEqual(0L, Allocations.AllocatedBytes(() =>
            {
                long sum = 0;
                for (var i = 0; i < 1000; i++)
                {
                    sum += Option.Catch(Zero, static (FormatException ex) => "bad").ValueOr(0);
                    sum += Option.CatchWhen(Zero, static ex => Option.None<string>()).ValueOr(0);
                }
                return sum;
            }));
        }

        [TestMethod]
        public void Collections_PredicateHelpers_DoNotAllocate()
        {
            int[] array = [1, 3, 4, 5];
            List<int> list = [1, 3, 4, 5];
            Assert.AreEqual(0L, Allocations.AllocatedBytes(() =>
            {
                long sum = 0;
                for (var i = 0; i < 1000; i++)
                {
                    sum += array.FirstOrNone(Even).ValueOr(0) + list.FirstOrNone(Even).ValueOr(0);
                    sum += array.SingleOrNone(Even).ValueOr(0) + list.SingleOrNone(Even).ValueOr(0);
                }
                return sum;
            }));
        }

        [TestMethod]
        public void Linq_DoNotAllocate()
        {
            Assert.AreEqual(0L, Allocations.AllocatedBytes(() =>
            {
                long sum = 0;
                for (var i = 0; i < 1000; i++)
                {
                    var option = i % 3 == 0 ? Option.None<int>() : Option.Some(i);
                    sum += option.SelectMany(Half, Add).ValueOr(0);
                    sum += option.WithException("error").SelectMany(CheckedSome, Add).ValueOr(0);
                }
                return sum;
            }));
        }

        [TestMethod]
        public void Combine_DoesNotAllocate()
        {
            Assert.AreEqual(0L, Allocations.AllocatedBytes(() =>
            {
                long sum = 0;
                for (var i = 0; i < 1000; i++)
                {
                    var either = i % 3 == 0 ? Option.None<int, string>("error") : Option.Some<int, string>(i);
                    var value = Option.Some<int, string>(i);
                    sum += (value, either).Combine(Add).ValueOr(0);
                    sum += (value, value, either).Combine(Add3).ValueOr(0);
                    sum += (value, value, value, either).Combine(Add4).ValueOr(0);
                }
                return sum;
            }));
        }

        [TestMethod]
        public void Partition_ArrayAllocatesOnlyItsResults()
        {
            var options = Enumerable.Range(0, 100).Select(i => i % 4 == 0 ? Option.None<int, string>("e") : Option.Some<int, string>(i)).ToArray();
            _ = options.Partition();
            var before = GC.GetAllocatedBytesForCurrentThread();
            var (values, exceptions) = options.Partition();
            var bytes = GC.GetAllocatedBytesForCurrentThread() - before;

            // Exactly two exact-size arrays: no enumerator, no growing list. (On 64-bit: 328 B + 224 B.)
            Assert.AreEqual(75, values.Count);
            Assert.AreEqual(25, exceptions.Count);
            Assert.AreEqual(ArrayBytes(75, sizeof(int)) + ArrayBytes(25, IntPtr.Size), bytes);
        }

        // Size of an array on the heap: object header, method table and length (one pointer each), then the elements, aligned.
        private static long ArrayBytes(int length, int elementSize)
        {
            var size = (3L * IntPtr.Size) + ((long)length * elementSize);
            return (size + IntPtr.Size - 1) / IntPtr.Size * IntPtr.Size;
        }
    }
}
