extern alias legacy;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;
using Tegl.Optional.Async;
using Tegl.Optional.Collections;
using Tegl.Optional.Linq;
using Legacy = legacy::Optional;
using LegacyCollections = legacy::Optional.Collections;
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

        private static readonly Func<int, bool> AtLeast900 = x => x >= 900;
        private static readonly Task<Option<int>> CompletedSome = Task.FromResult(Option.Some(21));
        private static readonly Func<int, Task<Option<int>>> HalfAsync = _ => CompletedSome;

        private int[] data = [];
        private List<int> list = [];
        private Legacy.Option<int>[] legacyOptions = [];
        private Option<int>[] options = [];
        private Task<Option<int>>[] optionTasks = [];

        private static bool HasValue(int i) => i % 3 != 0;

        [GlobalSetup]
        public void Setup()
        {
            data = Enumerable.Range(0, Count).Select(i => i * 7 % 1000).ToArray();
            list = [.. data];
            legacyOptions = data.Select((x, i) => HasValue(i) ? Legacy.Option.Some(x) : Legacy.Option.None<int>()).ToArray();
            options = data.Select((x, i) => HasValue(i) ? Option.Some(x) : Option.None<int>()).ToArray();
            optionTasks = options.Select(Task.FromResult).ToArray();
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

        // Async: Optional 4.0.0 has no async API, so the baseline is the same step written by hand with async/await.
        // Receiver tasks and delegate tasks are completed and cached, so allocations come from the code under test.

        [Benchmark(Baseline = true), BenchmarkCategory("AsyncMap")]
        public async Task<long> AsyncMapHandWritten()
        {
            long sum = 0;
            foreach (var optionTask in optionTasks)
            {
                sum += (await MapByHand(optionTask).ConfigureAwait(false)).ValueOr(0);
            }
            return sum;

            static async Task<Option<int>> MapByHand(Task<Option<int>> optionTask) => (await optionTask.ConfigureAwait(false)).Map(Twice);
        }

        [Benchmark, BenchmarkCategory("AsyncMap")]
        public async Task<long> AsyncMap()
        {
            long sum = 0;
            foreach (var optionTask in optionTasks)
            {
                sum += (await optionTask.MapAsync(Twice).ConfigureAwait(false)).ValueOr(0);
            }
            return sum;
        }

        [Benchmark(Baseline = true), BenchmarkCategory("AsyncFilter")]
        public async Task<long> AsyncFilterHandWritten()
        {
            long sum = 0;
            foreach (var optionTask in optionTasks)
            {
                sum += (await FilterByHand(optionTask).ConfigureAwait(false)).ValueOr(0);
            }
            return sum;

            static async Task<Option<int>> FilterByHand(Task<Option<int>> optionTask) => (await optionTask.ConfigureAwait(false)).Filter(DivisibleBy4);
        }

        [Benchmark, BenchmarkCategory("AsyncFilter")]
        public async Task<long> AsyncFilter()
        {
            long sum = 0;
            foreach (var optionTask in optionTasks)
            {
                sum += (await optionTask.FilterAsync(DivisibleBy4).ConfigureAwait(false)).ValueOr(0);
            }
            return sum;
        }

        [Benchmark(Baseline = true), BenchmarkCategory("AsyncFlatMap")]
        public async Task<long> AsyncFlatMapHandWritten()
        {
            long sum = 0;
            foreach (var option in options)
            {
                sum += (await FlatMapByHand(option).ConfigureAwait(false)).ValueOr(0);
            }
            return sum;

            static async Task<Option<int>> FlatMapByHand(Option<int> option) =>
                option.HasValue ? await HalfAsync(option.ValueOr(0)).ConfigureAwait(false) : Option.None<int>();
        }

        [Benchmark, BenchmarkCategory("AsyncFlatMap")]
        public async Task<long> AsyncFlatMap()
        {
            long sum = 0;
            foreach (var option in options)
            {
                sum += (await option.FlatMapAsync(HalfAsync).ConfigureAwait(false)).ValueOr(0);
            }
            return sum;
        }

        [Benchmark(Baseline = true), BenchmarkCategory("FirstOrNone")]
        public long FirstOrNoneLegacy()
        {
            long sum = 0;
            for (var i = 0; i < 64; i++)
            {
                sum += LegacyCollections.OptionCollectionExtensions.FirstOrNone(data, AtLeast900).ValueOr(0);
                sum += LegacyCollections.OptionCollectionExtensions.FirstOrNone(list, AtLeast900).ValueOr(0);
            }
            return sum;
        }

        [Benchmark, BenchmarkCategory("FirstOrNone")]
        public long FirstOrNone()
        {
            long sum = 0;
            for (var i = 0; i < 64; i++)
            {
                sum += data.FirstOrNone(AtLeast900).ValueOr(0);
                sum += list.FirstOrNone(AtLeast900).ValueOr(0);
            }
            return sum;
        }
    }
}
