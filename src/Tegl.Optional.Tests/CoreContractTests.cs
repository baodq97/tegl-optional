using System;
using System.Collections;
using System.Diagnostics.CodeAnalysis;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Tegl.Optional.Linq;
using Tegl.Optional.Unsafe;

namespace Tegl.Optional.Tests
{
    [TestClass]
    public class CoreContractTests
    {
        [TestMethod]
        public void None_Equality()
        {
            var none = new None();
            Assert.IsTrue(none.Equals(default(None)));
            Assert.IsTrue(none.Equals((object)default(None)));
            Assert.IsFalse(none.Equals((object)Option.None<int>()));
            Assert.IsFalse(none.Equals(null));
            Assert.IsTrue(none == default);
            Assert.IsFalse(none != default);
            Assert.AreEqual(default(None).GetHashCode(), none.GetHashCode());
            Assert.AreEqual("None", none.ToString());
        }

        [TestMethod]
        public void NotNull_NarrowsNullableValueTypes()
        {
            Assert.AreEqual(Option.Some(1), Option.Some<int?>(1).NotNull());
            Assert.AreEqual(Option.None<int>(), Option.Some<int?>(null).NotNull());
            Assert.AreEqual(Option.None<int>(), Option.None<int?>().NotNull());

            Assert.AreEqual(Option.Some<int, string>(1), Option.Some<int?, string>(1).NotNull("null"));
            Assert.AreEqual(Option.None<int, string>("null"), Option.Some<int?, string>(null).NotNull("null"));
            Assert.AreEqual(Option.None<int, string>("ex"), Option.None<int?, string>("ex").NotNull("null"));
            Assert.AreEqual(Option.None<int, string>("null"), Option.Some<int?, string>(null).NotNull(() => "null"));
            Assert.AreEqual(Option.Some<int, string>(1), Option.Some<int?, string>(1).NotNull(() => throw new AssertFailedException("Must be lazy.")));
        }

        [TestMethod]
        public void NotNull_NarrowsNullableReferenceTypes()
        {
            Option<string> some = Option.Some<string?>("a").NotNull();
            Assert.AreEqual(Option.Some("a"), some);
            Assert.AreEqual(Option.None<string>(), Option.Some<string?>(null).NotNull());

            Assert.AreEqual(Option.None<string, string>("null"), Option.Some<string?, string>(null).NotNull("null"));
            Assert.AreEqual(Option.None<string, string>("null"), Option.Some<string?, string>(null).NotNull(() => "null"));
            Assert.AreEqual(Option.Some<string, string>("a"), Option.Some<string?, string>("a").NotNull(() => throw new AssertFailedException("Must be lazy.")));
        }

        [TestMethod]
        [SuppressMessage("Performance", "CA1859:Use concrete types when possible for improved performance", Justification = "The test exercises the non-generic IEnumerator implementation.")]
        public void Enumerator_NonGeneric()
        {
            IEnumerator enumerator = Option.Some(1).GetEnumerator();
            Assert.IsTrue(enumerator.MoveNext());
            Assert.AreEqual(1, enumerator.Current);
            Assert.IsFalse(enumerator.MoveNext());
            Assert.ThrowsExactly<NotSupportedException>(enumerator.Reset);

            IEnumerator empty = Option.None<int, string>("ex").GetEnumerator();
            Assert.IsFalse(empty.MoveNext());
        }

        [TestMethod]
        public void Linq_SelectManyWithoutResultSelector()
        {
            Assert.AreEqual(Option.Some(2), Option.Some(4).SelectMany(v => Option.Some(v / 2)));
            Assert.AreEqual(Option.None<int>(), Option.Some(4).SelectMany(_ => Option.None<int>()));
            Assert.AreEqual(Option.None<int>(), Option.None<int>().SelectMany(v => Option.Some(v / 2)));
            Assert.AreEqual(Option.Some<int, string>(2), Option.Some<int, string>(4).SelectMany(v => Option.Some<int, string>(v / 2)));
            Assert.AreEqual(Option.None<int, string>("inner"), Option.Some<int, string>(4).SelectMany(_ => Option.None<int, string>("inner")));
            Assert.AreEqual(Option.None<int, string>("ex"), Option.None<int, string>("ex").SelectMany(v => Option.Some<int, string>(v / 2)));
        }

        [TestMethod]
        public void ValueOrFailure_UsesCustomMessage()
        {
            var maybe = Assert.ThrowsExactly<OptionValueMissingException>(() => Option.None<int>().ValueOrFailure(() => "custom"));
            Assert.AreEqual("custom", maybe.Message);

            var either = Assert.ThrowsExactly<OptionValueMissingException>(() => Option.None<int, string>("ex").ValueOrFailure(e => "custom " + e));
            Assert.AreEqual("custom ex", either.Message);

            Assert.AreEqual(1, Option.Some(1).ValueOrFailure(() => throw new AssertFailedException("Must be lazy.")));
            Assert.AreEqual(1, Option.Some<int, string>(1).ValueOrFailure(_ => throw new AssertFailedException("Must be lazy.")));
        }

        [TestMethod]
        public void OptionValueMissingException_Constructors()
        {
            var inner = new InvalidOperationException("inner");
            var exception = new OptionValueMissingException("message", inner);
            Assert.AreEqual("message", exception.Message);
            Assert.AreSame(inner, exception.InnerException);
            Assert.IsFalse(string.IsNullOrEmpty(new OptionValueMissingException().Message));
        }
    }
}
