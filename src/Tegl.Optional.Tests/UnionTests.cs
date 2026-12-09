using System;
using System.Diagnostics;
using System.Globalization;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Tegl.Optional.Tests
{
    [TestClass]
    public class UnionTests
    {
        private static string Describe(Option<int> option) => option switch
        {
            int value => $"some {value}",
            None => "none", // exhaustive without a discard; omitting this arm is CS8509
        };

        private static string Describe(Option<string> option) => option switch
        {
            string value => $"some {value}",
            None => "none", // non-nullable payload: no null arm required
        };

        private static string DescribeNullable(Option<string?> option) => option switch
        {
            string value => $"some {value}",
            None => "none",
            null => "some(null)", // nullable payload: the compiler requires this arm (CS8655)
        };

        private static string Describe(Option<int, string?> option) => option switch
        {
            int value => $"some {value}",
            string error => $"none {error}",
            null => "none(null)",
        };

        private static int Five() => 5;

        [TestMethod]
        public void Maybe_Switch()
        {
            Assert.AreEqual("some 42", Describe(Option.Some(42)));
            Assert.AreEqual("none", Describe(Option.None<int>()));
            Assert.AreEqual("none", Describe(default(Option<int>)));
            Assert.AreEqual("some x", Describe(Option.Some("x")));
            Assert.AreEqual("none", Describe(Option.None<string>()));
        }

        [TestMethod]
        public void Maybe_UnionConversions()
        {
            Option<int> some = Five();
            Assert.AreEqual(Option.Some(5), some);
            Assert.IsTrue(some == 5);

            Option<int> none = new None();
            Assert.AreEqual(Option.None<int>(), none);
            Assert.IsTrue(none is None);
            Assert.IsTrue(default(Option<int>) is None);
        }

        [TestMethod]
        public void Maybe_SomeNull()
        {
            var someNull = Option.Some<string?>(null);
            Assert.IsTrue(someNull.HasValue);
            Assert.AreEqual("some(null)", DescribeNullable(someNull));
            Assert.IsTrue(someNull is null);
            Assert.AreNotEqual(Option.None<string?>(), someNull);
        }

        [TestMethod]
        public void Maybe_Patterns()
        {
            var some = Option.Some(10);
            Assert.IsTrue(some is int value && value == 10);
            Assert.IsTrue(some is > 5 and < 20);
            Assert.IsTrue(some is not null);
            Assert.IsTrue(Option.None<int>() is None);
            Assert.IsFalse(Option.None<int>() is null);

            // A typed pattern unwraps the union; an untyped positional pattern would apply to the union itself.
            var name = Option.Some((First: "Ada", Last: "Lovelace"));
            Assert.IsTrue(name is ValueTuple<string, string> { Item1: "Ada" });
        }

        [TestMethod]
        public void Either_Switch()
        {
            Assert.AreEqual("some 1", Describe(Option.Some<int, string?>(1)));
            Assert.AreEqual("none boom", Describe(Option.None<int, string?>("boom")));
            Assert.AreEqual("none(null)", Describe(Option.None<int, string?>(null)));
        }

        [TestMethod]
        public void Either_UnionConversions()
        {
            Option<int, string> fromValue = Five();
            Option<int, string> fromException = "bad input";
            Assert.AreEqual(Option.Some<int, string>(5), fromValue);
            Assert.AreEqual(Option.None<int, string>("bad input"), fromException);
        }

        [TestMethod]
        public void Either_ExceptionTypeHierarchy()
        {
            Option<int, Exception> option = new InvalidOperationException("nope");
            var message = option switch
            {
                int value => value.ToString(CultureInfo.InvariantCulture),
                InvalidOperationException exception => "invalid: " + exception.Message,
                Exception exception => exception.Message,
                null => "null",
            };
            Assert.AreEqual("invalid: nope", message);
        }

        [TestMethod]
        public void Maybe_EqualityWithPlainValue()
        {
            // Documented in docs/MIGRATION.md: a value converts to Some(value), but not through object.
            var some = Option.Some(5);
            Assert.IsTrue(some.Equals(5));
            Assert.IsFalse(some.Equals(6));
            Assert.IsFalse(some.Equals((object)5));
            Assert.IsTrue(some == 5);
            Assert.IsFalse(Option.None<int>() == 0);
            Assert.IsTrue(some.Contains(5));
        }

        [TestMethod]
        public void UnionMembers_Value()
        {
            // The boxing fallback the compiler uses when TryGetValue does not apply.
            Assert.AreEqual(1, ((Option<int>.IUnionMembers)Option.Some(1)).Value);
            Assert.AreEqual(default(None), ((Option<int>.IUnionMembers)Option.None<int>()).Value);
            Assert.AreEqual(1, ((Option<int, string>.IUnionMembers)Option.Some<int, string>(1)).Value);
            Assert.AreEqual("ex", ((Option<int, string>.IUnionMembers)Option.None<int, string>("ex")).Value);
        }

        [TestMethod]
        public void Union_SwitchDoesNotAllocate()
        {
            static long Run()
            {
                long sum = 0;
                for (var i = 0; i < 1000; i++)
                {
                    var option = i % 3 == 0 ? Option.None<int>() : Option.Some(i);
                    var either = i % 3 == 0 ? Option.None<int, string>("error") : Option.Some<int, string>(i);
                    sum += option switch { int value => value, None => -1 };
                    sum += either switch { int value => value, string => -2 };
                }
                return sum;
            }

            // Measure once the JIT has optimized the loop: unoptimized code may box temporarily.
            var stopwatch = Stopwatch.StartNew();
            long allocated;
            do
            {
                var before = GC.GetAllocatedBytesForCurrentThread();
                Run();
                allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            }
            while (allocated != 0 && stopwatch.ElapsedMilliseconds < 5000);

            Assert.AreEqual(0L, allocated);
        }
    }
}
