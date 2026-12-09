using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Tegl.Optional.Collections;

namespace Tegl.Optional.Tests
{
    // The collection operators have separate code paths for IList<T>, IReadOnlyList<T> and plain
    // sequences. Every path is checked against a reference implementation over the same inputs.
    [TestClass]
    public class CollectionShapeTests
    {
        private static readonly int[][] Inputs =
        [
            [],
            [5],
            [1, 2, 3, 4],
            [2, 4, 6],
            [1, 3, 4, 5],
        ];

        private static readonly Func<int, bool>[] Predicates =
        [
            x => x % 2 == 0,
            x => x > 100,
            x => x > 0,
        ];

        private static readonly int[] Indexes = [-1, 0, 1, 3, 4, 10];

        private static IEnumerable<(string Shape, IEnumerable<int> Source)> Shapes(int[] input)
        {
            yield return ("array", input);
            yield return ("List", new List<int>(input));
            yield return ("IReadOnlyList", new ReadOnlyListOnly(input));
            yield return ("sequence", Lazy(input));
        }

        private static IEnumerable<int> Lazy(int[] input)
        {
            foreach (var x in input)
            {
                yield return x;
            }
        }

        private static Option<int> Expected(int[] matches, Func<int[], int> pick, bool when) =>
            when ? Option.Some(pick(matches)) : Option.None<int>();

        private static void ForEachShape(Action<int[], string, IEnumerable<int>> check)
        {
            foreach (var input in Inputs)
            {
                foreach (var (shape, source) in Shapes(input))
                {
                    check(input, shape, source);
                }
            }
        }

        private static string Describe(int[] input, string shape) => $"[{string.Join(", ", input)}] as {shape}";

        [TestMethod]
        public void FirstOrNone_AllShapes() => ForEachShape((input, shape, source) =>
        {
            Assert.AreEqual(Expected(input, m => m[0], input.Length > 0), source.FirstOrNone(), Describe(input, shape));
            foreach (var predicate in Predicates)
            {
                var matches = input.Where(predicate).ToArray();
                Assert.AreEqual(Expected(matches, m => m[0], matches.Length > 0), source.FirstOrNone(predicate), Describe(input, shape));
            }
        });

        [TestMethod]
        public void LastOrNone_AllShapes() => ForEachShape((input, shape, source) =>
        {
            Assert.AreEqual(Expected(input, m => m[^1], input.Length > 0), source.LastOrNone(), Describe(input, shape));
            foreach (var predicate in Predicates)
            {
                var matches = input.Where(predicate).ToArray();
                Assert.AreEqual(Expected(matches, m => m[^1], matches.Length > 0), source.LastOrNone(predicate), Describe(input, shape));
            }
        });

        [TestMethod]
        public void SingleOrNone_AllShapes() => ForEachShape((input, shape, source) =>
        {
            // Unlike Enumerable.Single, more than one element gives None instead of throwing.
            Assert.AreEqual(Expected(input, m => m[0], input.Length == 1), source.SingleOrNone(), Describe(input, shape));
            foreach (var predicate in Predicates)
            {
                var matches = input.Where(predicate).ToArray();
                Assert.AreEqual(Expected(matches, m => m[0], matches.Length == 1), source.SingleOrNone(predicate), Describe(input, shape));
            }
        });

        [TestMethod]
        public void ElementAtOrNone_AllShapes() => ForEachShape((input, shape, source) =>
        {
            foreach (var index in Indexes)
            {
                var expected = index >= 0 && index < input.Length ? Option.Some(input[index]) : Option.None<int>();
                Assert.AreEqual(expected, source.ElementAtOrNone(index), $"{Describe(input, shape)}, index {index}");
            }
        });

        [TestMethod]
        public void GetValueOrNone_AllShapes()
        {
            var pairs = new[] { KeyValuePair.Create("a", 1), KeyValuePair.Create("b", 2) };
            IEnumerable<KeyValuePair<string, int>>[] sources =
            [
                new Dictionary<string, int>(pairs),
                new SortedDictionary<string, int>(new Dictionary<string, int>(pairs)),
                pairs,
                pairs.Where(_ => true),
            ];

            foreach (var source in sources)
            {
                Assert.AreEqual(Option.Some(2), source.GetValueOrNone("b"), source.GetType().Name);
                Assert.AreEqual(Option.None<int>(), source.GetValueOrNone("c"), source.GetType().Name);
            }
        }

        [TestMethod]
        public void Operators_StopEnumeratingEarly()
        {
            // First/ElementAt/Single must not enumerate past the point where the answer is known,
            // so they also work on infinite sequences.
            Assert.AreEqual(Option.Some(0), Naturals().FirstOrNone());
            Assert.AreEqual(Option.Some(11), Naturals().FirstOrNone(x => x > 10));
            Assert.AreEqual(Option.Some(5), Naturals().ElementAtOrNone(5));
            Assert.AreEqual(Option.None<int>(), Naturals().SingleOrNone());
            Assert.AreEqual(Option.None<int>(), Naturals().SingleOrNone(x => x % 2 == 0));
        }

        private static IEnumerable<int> Naturals()
        {
            for (var i = 0; ; i++)
            {
                yield return i;
            }
        }

        [TestMethod]
        public void Operators_RejectNullArguments()
        {
            IEnumerable<int> nullSource = null!;
            Func<int, bool> nullPredicate = null!;
            int[] source = [1];

            Assert.ThrowsExactly<ArgumentNullException>(() => nullSource.FirstOrNone());
            Assert.ThrowsExactly<ArgumentNullException>(() => nullSource.LastOrNone());
            Assert.ThrowsExactly<ArgumentNullException>(() => nullSource.SingleOrNone());
            Assert.ThrowsExactly<ArgumentNullException>(() => nullSource.ElementAtOrNone(0));
            Assert.ThrowsExactly<ArgumentNullException>(() => source.FirstOrNone(nullPredicate));
            Assert.ThrowsExactly<ArgumentNullException>(() => source.LastOrNone(nullPredicate));
            Assert.ThrowsExactly<ArgumentNullException>(() => source.SingleOrNone(nullPredicate));
        }

        // Implements IReadOnlyList<T> but not IList<T>, to reach the IReadOnlyList<T> code paths.
        private sealed class ReadOnlyListOnly(int[] items) : IReadOnlyList<int>
        {
            public int this[int index] => items[index];

            public int Count => items.Length;

            public IEnumerator<int> GetEnumerator() => ((IEnumerable<int>)items).GetEnumerator();

            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }
    }
}
