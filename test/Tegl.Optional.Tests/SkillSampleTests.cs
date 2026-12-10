using System.Net;
using System.Net.Http;
using System.Threading;
using Tegl.Optional.Async;
using Tegl.Optional.Collections;
using Tegl.Optional.Linq;

namespace Tegl.Optional.Tests
{
    // The code the Claude Code skill (plugins/tegl-optional/skills/tegl-optional/SKILL.md) teaches, compiled and run.
    // When an API change breaks a test here, update the skill in the same PR. Each test names the skill's section.
    [TestClass]
    public class SkillSampleTests
    {
        private sealed record User(int Id, string Email, string Name, bool IsActive);

        private sealed record UserDto(int Id, string Name);

        private sealed record Error(string Code, string Description)
        {
            public static Error NotFound(string code, string description) => new(code, description);

            public static Error Forbidden(string code, string description) => new(code, description);

            public static Error Failure(string code, string description) => new(code, description);
        }

        private static readonly List<User> Users = [new(1, "a@x", "Ann", true), new(2, "b@x", "Bob", false)];
        private static readonly int[] Ids = [1, 2];
        private static readonly string[] InactiveCodes = ["Api.User.Inactive"];

        // "Create options with union conversions": return the value or the error.
        private static Option<User, Error> Find(int id)
        {
            var user = Users.Find(u => u.Id == id);
            if (user is null) return Error.NotFound("User.NotFound", $"No user {id}");
            return user;
        }

        private static async Task<Option<User, Error>> LoadAsync(int id)
        {
            await Task.Yield();
            if (id > 2) return Error.NotFound("User.NotFound", "No user");
            return Users[id - 1];
        }

        private static Task<User?> FindNullableAsync(int id) => Task.FromResult(Users.Find(u => u.Id == id));

        private static async Task<T> FailAsync<T>(Exception exception)
        {
            await Task.Yield();
            throw exception;
        }

        [TestMethod]
        public async Task CreateOptions()
        {
            Assert.AreEqual("Ann", Find(1).Match(u => u.Name, e => e.Code));
            Assert.AreEqual("User.NotFound", Find(9).Match(u => u.Name, e => e.Code));
            Assert.AreEqual("Ann", (await LoadAsync(1).ConfigureAwait(false)).Match(u => u.Name, e => e.Code));

            var pick = new Func<bool, Option<User, Error>>(ok => ok ? Users[0] : Error.NotFound("x", "y"));
            Assert.IsTrue(pick(true).HasValue);

            var byEmail = Users.Find(u => u.Email == "z").SomeNotNull(Error.NotFound("User.NotFound", "No such user"));
            Assert.IsFalse(byEmail.HasValue);
            var found = await FindNullableAsync(1).SomeNotNullAsync(Error.NotFound("User.NotFound", "No such user")).ConfigureAwait(false);
            Assert.IsTrue(found.HasValue);
            var total = await Task.FromResult<int?>(null).ToOptionAsync(Error.NotFound("Total.Missing", "No total")).ConfigureAwait(false);
            Assert.IsFalse(total.HasValue);
            int? nullableInt = 3;
            Assert.AreEqual(Option.Some(3), nullableInt.ToOption());
        }

        [TestMethod]
        public void CompilerTraps()
        {
            // A conditional inside a lambda needs the lambda's return type (CS0411 otherwise).
            var active = Find(2).FlatMap(Option<User, Error> (u) => u.IsActive ? u : Error.Forbidden("User.Inactive", "Inactive"));
            Assert.IsFalse(active.HasValue);

            // T == TException: explicit type arguments (CS0457 otherwise).
            var same = Option.Some<string, string>("v");
            Assert.IsTrue(same.HasValue);
        }

        [TestMethod]
        public async Task CompilerTraps_ThrowOnlyCatchAsyncTakesTypeArguments()
        {
            var result = await Option.CatchAsync<int, HttpRequestException, Error>(
                ct => throw new HttpRequestException("down"),
                ex => Error.Failure("a", "b"),
                CancellationToken.None).ConfigureAwait(false);
            Assert.IsFalse(result.HasValue);
        }

        [TestMethod]
        public void Compose()
        {
            var logged = new List<string>();
            var dto = Find(2)
                .Filter(u => u.IsActive, () => Error.Forbidden("User.Inactive", "Inactive user"))
                .Map(u => new UserDto(u.Id, u.Name))
                .MapException(e => e with { Code = "Api." + e.Code })
                .TapException(e => logged.Add(e.Code));
            Assert.AreEqual("Api.User.Inactive", dto.Match(d => d.Name, e => e.Code));
            CollectionAssert.AreEqual(InactiveCodes, logged);

            var view = from u in Find(1) from o in Find(2) select (u.Name, o.Name);
            Assert.AreEqual(Option.Some<(string, string), Error>(("Ann", "Bob")), view);
            Assert.AreEqual("guest", Find(9).Map(u => u.Name).ValueOr("guest"));
        }

        [TestMethod]
        public void ReadWithoutSentinels()
        {
            var result = Find(9);
            Assert.IsTrue(result.TryGetException(out var error));
            Assert.AreEqual("User.NotFound", error.Code);
            Assert.IsTrue(Find(1).TryGetValue(out var user));
            Assert.AreEqual("Ann", user.Name);
            Assert.AreEqual("Ann", Label(Find(1)));
            Assert.AreEqual("User.NotFound", Label(Find(9)));
        }

        private static string Label(Option<User, Error> result) => result switch { User u => u.Name, Error e => e.Code };

        [TestMethod]
        public async Task Collections()
        {
            Option<User, Error>[] options = [Find(1), Find(9), Find(2)];
            Assert.AreEqual(2, options.Values().Count());
            Assert.AreEqual(1, options.Exceptions().Count());
            var (values, errors) = options.Partition();
            Assert.AreEqual(2, values.Count);
            Assert.AreEqual(1, errors.Count);
            Assert.IsFalse(options.Sequence().HasValue);
            var loaded = await Ids.TraverseAsync(LoadAsync).ConfigureAwait(false);
            Assert.AreEqual(2, loaded.Match(l => l.Count, _ => 0));
            Assert.AreEqual(Option.Some(Users[1]), Users.FirstOrNone(u => !u.IsActive));
        }

        [TestMethod]
        public async Task Combine()
        {
            var report = (Find(1), Find(2), Find(1)).Combine((a, b, c) => a.Name + b.Name + c.Name);
            Assert.AreEqual(Option.Some<string, Error>("AnnBobAnn"), report);
            var profile = await (LoadAsync(1), LoadAsync(2)).CombineAsync((a, b) => a.Name + b.Name).ConfigureAwait(false);
            Assert.AreEqual(Option.Some<string, Error>("AnnBob"), profile);
        }

        [TestMethod]
        public async Task CatchAtBoundaries()
        {
            var fees = await Option.CatchAsync(
                ct => FailAsync<int[]>(new HttpRequestException("down")),
                (HttpRequestException ex) => Error.Failure("Fees.Unavailable", "Fee service unavailable"),
                CancellationToken.None).ConfigureAwait(false);
            Assert.AreEqual("Fees.Unavailable", fees.Match(_ => "", e => e.Code));

            var response = await Option.CatchWhenAsync(ct => FailAsync<string>(new HttpRequestException("x", null, HttpStatusCode.NotFound)), ex => ex switch
            {
                HttpRequestException { StatusCode: HttpStatusCode.NotFound } => Error.NotFound("Http.NotFound", "Not found"),
                HttpRequestException => Error.Failure("Http.Failed", "Upstream failed"),
                _ => Option.None<Error>(),
            }, CancellationToken.None).ConfigureAwait(false);
            Assert.AreEqual("Http.NotFound", response.Match(_ => "", e => e.Code));

            var port = Option.Catch(() => int.Parse("x", CultureInfo.InvariantCulture), (FormatException ex) => Error.Failure("Port", "Not a number"));
            Assert.IsFalse(port.HasValue);
        }

        [TestMethod]
        public async Task AsyncChains()
        {
            var name = await LoadAsync(1)
                .MapAsync(u => u.Name)
                .FilterAsync(n => n.Length > 0, () => Error.Forbidden("Name.Empty", "Empty"))
                .ConfigureAwait(false);
            Assert.AreEqual(Option.Some<string, Error>("Ann"), name);
        }

        // "Compiler traps": a union as TError. `return new RecordMissing();` would be CS0029 (two user-defined
        // conversions), so the skill and README return a factory's result or cast to the union.
        private static Option<int, DomainRefusal> FindStock(bool missing) =>
            missing ? Refuse.Missing("Stock.Missing") : 5;

        private static Option<int, DomainRefusal> FindStockWithCast() => (DomainRefusal)new RecordMissing("Stock.Missing");

        [TestMethod]
        public void UnionErrorType_ConvertsThroughTheUnion()
        {
            Assert.AreEqual(5, FindStock(missing: false).ValueOr(0));
            Assert.IsTrue(FindStock(missing: true).TryGetException(out var refusal));
            Assert.IsTrue(refusal is RecordMissing { Code: "Stock.Missing" });
            Assert.IsTrue(FindStockWithCast().TryGetException(out var cast));
            Assert.IsTrue(cast is RecordMissing);
            Option<int, DomainRefusal> conflict = Refuse.Conflict("Stock.Locked");
            Assert.IsTrue(conflict.TryGetException(out var locked) && locked is DomainConflict);
        }

        // "A union is a struct": a type test through a generic TError sees the union, not its case.
        private static bool IsCase<TCase, TError>(TError error) => error is TCase;

        [TestMethod]
        public void UnionErrorType_TypeTestsNeedTheConcreteUnion()
        {
            DomainRefusal refusal = new RecordMissing("Stock.Missing");
            Assert.IsTrue(refusal is RecordMissing);
            Assert.IsFalse(IsCase<RecordMissing, DomainRefusal>(refusal));
        }
    }

    internal sealed record RecordMissing(string Code);

    internal sealed record DomainConflict(string Code);

    internal union DomainRefusal(RecordMissing, DomainConflict);

    internal static class Refuse
    {
        public static DomainRefusal Missing(string code) => new RecordMissing(code);

        public static DomainRefusal Conflict(string code) => new DomainConflict(code);
    }
}
