extern alias legacy;

using System;
using System.Linq;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;
using Tegl.Optional.Linq;
using Legacy = legacy::Optional;
using LegacyLinq = legacy::Optional.Linq;

namespace Tegl.Optional.Benchmarks
{
    // Each category runs the same work on Optional 4.0.0 (baseline) and Tegl.Optional, over 1024 options
    // of which a third are empty. Delegates are static and non-capturing, so any allocation reported
    // comes from the library.
    [MemoryDiagnoser]
    [GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
    [CategoriesColumn]
    public class OptionBenchmarks
    {
        private const int Count = 1024;
        private const string Missing = "missing";

        private static readonly Func<int, int> Twice = x => x * 2;
        private static readonly Func<int, bool> DivisibleBy4 = x => x % 4 == 0;
        private static readonly Func<int, Legacy.Option<int>> HalfLegacy = x => Legacy.Option.Some(x / 2);
        private static readonly Func<int, Option<int>> Half = x => Option.Some(x / 2);
        private static readonly Func<int, Legacy.Option<int, string>> CheckedLegacy = x => x > 100 ? Legacy.Option.Some<int, string>(x) : Legacy.Option.None<int, string>("small");
        private static readonly Func<int, Option<int, string>> Checked = x => x > 100 ? Option.Some<int, string>(x) : Option.None<int, string>("small");
        private static readonly Func<string, string> Exclaim = e => e + "!";
        private static readonly Func<int, long> Identity = v => v;
        private static readonly Func<long> MinusOne = () => -1;
        private static readonly Func<string, long> NegativeLength = e => -e.Length;
        private static readonly Func<int, int, int> Add = (x, y) => x + y;

        private int[] data = [];
        private Legacy.Option<int>[] legacyOptions = [];
        private Option<int>[] options = [];

        private static bool HasValue(int i) => i % 3 != 0;

        [GlobalSetup]
        public void Setup()
        {
            data = Enumerable.Range(0, Count).Select(i => i * 7 % 1000).ToArray();
            legacyOptions = data.Select((x, i) => HasValue(i) ? Legacy.Option.Some(x) : Legacy.Option.None<int>()).ToArray();
            options = data.Select((x, i) => HasValue(i) ? Option.Some(x) : Option.None<int>()).ToArray();
        }

        [Benchmark(Baseline = true), BenchmarkCategory("Match")]
        public long MatchLegacy()
        {
            long sum = 0;
            foreach (var option in legacyOptions)
            {
                sum += option.Match(Identity, MinusOne);
            }
            return sum;
        }

        [Benchmark, BenchmarkCategory("Match")]
        public long Match()
        {
            long sum = 0;
            foreach (var option in options)
            {
                sum += option.Match(Identity, MinusOne);
            }
            return sum;
        }

        [Benchmark, BenchmarkCategory("Match")]
        public long Switch()
        {
            long sum = 0;
            foreach (var option in options)
            {
                sum += option switch { int value => value, None => -1 };
            }
            return sum;
        }

        [Benchmark(Baseline = true), BenchmarkCategory("MaybePipeline")]
        public long MaybePipelineLegacy()
        {
            long sum = 0;
            foreach (var option in legacyOptions)
            {
                sum += option.Map(Twice).Filter(DivisibleBy4).FlatMap(HalfLegacy).ValueOr(0);
            }
            return sum;
        }

        [Benchmark, BenchmarkCategory("MaybePipeline")]
        public long MaybePipeline()
        {
            long sum = 0;
            foreach (var option in options)
            {
                sum += option.Map(Twice).Filter(DivisibleBy4).FlatMap(Half).ValueOr(0);
            }
            return sum;
        }

        [Benchmark(Baseline = true), BenchmarkCategory("EitherPipeline")]
        public long EitherPipelineLegacy()
        {
            long sum = 0;
            foreach (var option in legacyOptions)
            {
                sum += option.WithException(Missing).Map(Twice).FlatMap(CheckedLegacy).MapException(Exclaim).Match(Identity, NegativeLength);
            }
            return sum;
        }

        [Benchmark, BenchmarkCategory("EitherPipeline")]
        public long EitherPipeline()
        {
            long sum = 0;
            foreach (var option in options)
            {
                sum += option.WithException(Missing).Map(Twice).FlatMap(Checked).MapException(Exclaim).Match(Identity, NegativeLength);
            }
            return sum;
        }

        [Benchmark(Baseline = true), BenchmarkCategory("Foreach")]
        public long ForeachLegacy()
        {
            long sum = 0;
            foreach (var option in legacyOptions)
            {
                foreach (var value in option)
                {
                    sum += value;
                }
            }
            return sum;
        }

        [Benchmark, BenchmarkCategory("Foreach")]
        public long Foreach()
        {
            long sum = 0;
            foreach (var option in options)
            {
                foreach (var value in option)
                {
                    sum += value;
                }
            }
            return sum;
        }

        [Benchmark(Baseline = true), BenchmarkCategory("LinqSelectMany")]
        public long LinqSelectManyLegacy()
        {
            long sum = 0;
            foreach (var option in legacyOptions)
            {
                sum += LegacyLinq.OptionLinqExtensions.SelectMany(option, HalfLegacy, Add).ValueOr(0);
            }
            return sum;
        }

        [Benchmark, BenchmarkCategory("LinqSelectMany")]
        public long LinqSelectMany()
        {
            long sum = 0;
            foreach (var option in options)
            {
                sum += option.SelectMany(Half, Add).ValueOr(0);
            }
            return sum;
        }
    }
}
