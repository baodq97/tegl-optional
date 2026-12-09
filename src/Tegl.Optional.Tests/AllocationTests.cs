using System;
using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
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
        private static readonly Func<int, Option<int, string>> CheckedSome = x => Option.Some<int, string>(x);
        private static readonly Func<string, int> ErrorLength = x => x.Length; // must not allocate itself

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
            Assert.AreEqual(0L, Allocations.AllocatedBytes(() =>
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
                GC.KeepAlive(sum);
            }));
        }
    }
}
