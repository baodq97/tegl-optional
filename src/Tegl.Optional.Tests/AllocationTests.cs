using System;
using System.Diagnostics;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Tegl.Optional.Tests
{
    [TestClass]
    public class AllocationTests
    {
        private static readonly Func<int, int> Twice = x => x * 2;
        private static readonly Func<int, bool> Even = x => x % 2 == 0;
        private static readonly Func<int, Option<int>> Half = x => Option.Some(x / 2);
        private static readonly Func<int, Option<int, string>> CheckedHalf = x => Option.Some<int, string>(x / 2);
        private static readonly Func<string, int> ErrorLength = x => x.Length; // must not allocate itself

        // Measures once the JIT has optimized the code: unoptimized (Tier-0) code may box temporarily.
        private static long AllocatedBytes(Action action)
        {
            var stopwatch = Stopwatch.StartNew();
            long allocated;
            do
            {
                var before = GC.GetAllocatedBytesForCurrentThread();
                action();
                allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            }
            while (allocated != 0 && stopwatch.ElapsedMilliseconds < 5000);
            return allocated;
        }

        [TestMethod]
        public void Maybe_Combinators_DoNotAllocate()
        {
            Assert.AreEqual(0L, AllocatedBytes(() =>
            {
                long sum = 0;
                for (var i = 0; i < 1000; i++)
                {
                    var option = i % 3 == 0 ? Option.None<int>() : Option.Some(i);
                    sum += option.Map(Twice).Filter(Even).FlatMap(Half).ValueOr(0);
                    sum += i.SomeWhen(Even).ValueOr(0) + i.NoneWhen(Even).ValueOr(0);
                    foreach (var value in option)
                    {
                        sum += value;
                    }
                }
                GC.KeepAlive(sum);
            }));
        }

        [TestMethod]
        public void Either_Combinators_DoNotAllocate()
        {
            Assert.AreEqual(0L, AllocatedBytes(() =>
            {
                long sum = 0;
                for (var i = 0; i < 1000; i++)
                {
                    var option = i % 3 == 0 ? Option.None<int>() : Option.Some(i);
                    var either = option.WithException("error").Map(Twice).FlatMap(CheckedHalf).MapException(ErrorLength);
                    sum += either.ValueOr(0) + either.WithoutException().ValueOr(0);
                    sum += i.NoneWhen(Even, "even").ValueOr(0);
                    foreach (var value in either)
                    {
                        sum += value;
                    }
                }
                GC.KeepAlive(sum);
            }));
        }
    }
}
