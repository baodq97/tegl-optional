namespace Tegl.Optional.Async.Tests
{
    internal static class ValueGenerator
    {
        public static async Task<T> DelayedValue<T>(T value)
        {
            // Long enough for a test to build its whole continuation chain before the value is produced.
            await Task.Delay(100).ConfigureAwait(false);
            return value;
        }

        public static Task<Option<T>> DelayedSome<T>(T value) => DelayedValue(value.Some());
        public static Task<Option<T, TException>> DelayedSome<T, TException>(T value) => DelayedValue(value.Some<T, TException>());

        public static Task<Option<T>> DelayedNone<T>() => DelayedValue(Option.None<T>());
        public static Task<Option<T, TException>> DelayedNone<T, TException>(TException exception) => DelayedValue(Option.None<T, TException>(exception));
    }
}
