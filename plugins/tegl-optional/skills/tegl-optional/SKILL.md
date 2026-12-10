---
name: tegl-optional
description: Write, refactor and review C# that uses Tegl.Optional (Option<T>, Option<T, TException>), the .NET 11 successor of nlkl Optional 4.0 and Optional.Async. Use it whenever a .csproj references Tegl.Optional, Optional or Optional.Async, or the code returns or chains options (Some, None, Map, FlatMap, Filter, Match, ValueOr, MapAsync), even if the user only says "the option library", "result type" or "railway". Also use it to add error handling at HTTP, database or file boundaries in such a project, to combine several results, and to migrate from Optional 4.0. Your memory of Optional 4.0 is out of date for this library.
license: MIT
---

# Tegl.Optional

Tegl.Optional 5 (.NET 11, C# 15) is the maintained fork of nlkl/Optional 4.0. Most method names are the same, but
the namespaces, the way options are created, the async error rules and several APIs are new. Code written from
memory of Optional 4.0 compiles against the wrong package or misses the better API, so check against this page.
This page is complete for everyday work. For more detail, the
[README](https://github.com/baodq97/tegl-optional/blob/main/README.md) documents every method, and the
[migration guide](https://github.com/baodq97/tegl-optional/blob/main/docs/MIGRATION.md) lists every break.

## Namespaces
```csharp
using Tegl.Optional;              // Option, Option<T>, Option<T, TException>, Combine, SomeNotNull, ToOption
using Tegl.Optional.Async;        // MapAsync, FlatMapAsync, FilterAsync, TapAsync, CombineAsync, SomeNotNullAsync
using Tegl.Optional.Collections;  // FirstOrNone, Values, Exceptions, Partition, Sequence, Traverse(Async)
using Tegl.Optional.Linq;         // query syntax over options (Tegl.Optional.Async.Linq over tasks)
using Tegl.Optional.Unsafe;       // ValueOrFailure, ValueOrDefault: tests and proven invariants only
```
`using Optional;` and `using Optional.Async;` belong to the old packages. The package is `Tegl.Optional` alone;
async support is built in, so there is no separate async package.

## Choose the type
- `Option<T>`: the value may be absent and the reason does not matter (lookups, parsing).
- `Option<T, TError>`: an expected failure the caller handles or reports (not found, validation, an unavailable
  service). Use the project's error record as `TError`, not a string or an exception, so callers can switch on codes.
- Bugs and broken invariants stay exceptions; wrapping them in options hides them.
- `default(Option<T, E>)` is the exceptional case holding `default(E)`, so always return a real value or error.

## Create options with union conversions
Both option types are C# unions: a value or an error converts implicitly to the option the method returns.
The explicit `Option.Some<T, E>(x)` style is Optional 4.0 noise.

```csharp
public Option<User, Error> Find(int id)
{
    var user = users.Find(u => u.Id == id);
    if (user is null) return Error.NotFound("User.NotFound", $"No user {id}");
    return user;                                   // also works in async Task<Option<User, Error>> methods
}
public Option<User, Error> Pick(bool ok) => ok ? user : error;   // the declared return type drives the conversion

return users.Find(u => u.Email == email).SomeNotNull(Error.NotFound("User.NotFound", "No such user")); // T?
var user = await db.Users.FindAsync(id).SomeNotNullAsync(Error.NotFound(...));  // Task<T?>/ValueTask<T?>, classes
var total = await GetTotalAsync().ToOptionAsync(Error.NotFound(...));           // Task<int?>, structs
Option<int> count = nullableInt.ToOption();
```

## Compiler traps (verified)
- **No target type, no conversion.** Inside a lambda, `FlatMap(u => u.IsActive ? u : error)` fails with CS0411:
  the conditional has no type of its own. Give the lambda its return type:
  `FlatMap(Option<User, Error> (u) => u.IsActive ? u : error)`, or use `Filter` (below), which is usually what
  the code means.
- **Same type on both sides.** When `T` and `TError` are the same type (`Option<string, string>`), the conversion
  is ambiguous (CS0457): write `Option.Some<string, string>(x)` / `Option.None<string, string>(e)`. Prefer a
  dedicated error type, which also keeps `switch` working (it cannot tell the cases apart when the types match).
- **An operation that only throws** gives `Option.CatchAsync` nothing to infer from (CS0411): pass the type
  arguments, `Option.CatchAsync<int, HttpRequestException, Error>(...)`.
- **A union as `TError`** (`union DomainRefusal(RecordMissing, DomainConflict)`): a case does not convert to the
  option on its own. `return new RecordMissing();` gives CS0029 (CS1503 as an argument), because it would take two
  user-defined conversions. Return a factory's result (`Refuse.Missing()`, typed `DomainRefusal`) or cast
  (`(DomainRefusal)new RecordMissing()`). A class hierarchy (an abstract record base) has no such problem.
- **A union is a struct.** A type test through a generic `TError` (`error is RecordMissing` inside a method generic
  in `TError`) tests the union itself and is always `false`. Write helpers that inspect cases (test assertions,
  mappers) for the concrete union type.

## Compose instead of unwrapping
```csharp
var dto = Find(id)
    .Filter(u => u.IsActive, () => Error.Forbidden("User.Inactive", "Inactive user"))
    .Map(u => new UserDto(u.Id, u.Name))
    .MapException(e => e with { Code = "Api." + e.Code })
    .TapException(e => logger.LogWarning("Lookup failed: {Code}", e.Code));
```
- `Map` (value → value), `FlatMap` (value → option), `Filter(predicate, () => error)`, `MapException`.
- Pass `() => error` rather than an error instance when the error is built with any work: the factory runs only on
  failure, while an instance is built on every call.
- Side effects (logging, metrics) go in `Tap`/`TapException`/`TapAsync`, so the transformation stays pure. `Tap`
  rejects async lambdas at compile time; use `TapAsync`.
- Several dependent steps read better as query syntax than nested `FlatMap`:
  `from u in Find(id) from o in FindOrder(u) select new View(u, o)` (`using Tegl.Optional.Linq;`).
- Unwrap once, at the edge (endpoint, UI): `Match(some, none)`, `ValueOr(fallback)`, or a `switch`. In ASP.NET
  Core, `switch` into `TypedResults` and declare `Results<Ok<T>, NotFound, ...>` as the handler's return type, so
  OpenAPI lists every response: `result switch { Dto d => TypedResults.Ok(d), Error e => ... }`.
- In tests, assert without `ValueOrFailure`: `Assert.IsTrue(result.TryGetValue(out var value), $"Refused: {result}")`.
  Or use a small helper that throws with the error in its message. `Assert.AreEqual(Option.Some<int, Error>(3), result)`
  also works, because options compare by value.

Read the value or the error without sentinels or `ValueOrFailure`:
```csharp
if (result.TryGetException(out var error)) return error;          // instead of Match(_ => throw ..."should not reach here", e => e)
if (result.TryGetValue(out var user)) Use(user);
var label = result switch { User u => u.Name, Error e => e.Code };
```

## Collections
`options.Values()`, `options.Exceptions()`, `var (values, errors) = options.Partition();` (one pass),
`options.Sequence()` (all values or the first error), `await ids.TraverseAsync(id => LoadAsync(id, ct))`
(one at a time, stops at the first error), and `FirstOrNone`/`SingleOrNone`/`GetValueOrNone` instead of
`...OrDefault` plus a null check.

## Independent results: Combine
When several results don't depend on each other, combine them instead of checking `HasValue` one by one:
```csharp
Option<Report, Error> report = (categories, types, notes).Combine((c, t, n) => new Report(c, t, n));  // 2 to 4
var profile = await (GetUserAsync(id, ct), GetOrdersAsync(id, ct))
    .CombineAsync((user, orders) => new Profile(user, orders));
```
The first error in tuple order wins. `CombineAsync` takes tasks that are already running (so they run in parallel)
and waits for all of them, so none is left running unobserved; a fault or cancellation still wins over an error.
All options share the error type.

## Exceptions at I/O boundaries: Catch
Expected failures of an I/O call (HTTP, database, file) become errors at the call; everything else stays an
exception. A hand-written `catch (Exception)` around the whole method also catches cancellation, which turns a
client hanging up into a logged failure and a 500, and it tends to copy `ex.Message` into public responses.

```csharp
var fees = await Option.CatchAsync(
    ct => http.GetFromJsonAsync<Fee[]>(url, ct),
    (HttpRequestException ex) => Error.Failure("Fees.Unavailable", "Fee service unavailable"),  // the parameter type picks what is caught
    cancellationToken);

var response = await Option.CatchWhenAsync(ct => client.SendAsync(request, ct), ex => ex switch
{
    HttpRequestException { StatusCode: HttpStatusCode.NotFound } => Error.NotFound("Http.NotFound", "Not found"),
    HttpRequestException => Error.Failure("Http.Failed", "Upstream failed"),
    _ => Option.None<Error>(),                  // anything else is rethrown unchanged
}, cancellationToken);

var port = Option.Catch(() => int.Parse(text, CultureInfo.InvariantCulture), (FormatException ex) => Error.Validation("Port", "Not a number"));
```
- `OperationCanceledException` is never caught, so cancellation stays cancellation. An `HttpClient` timeout is
  one too; if it must become an error, catch `TaskCanceledException { InnerException: TimeoutException }` inside
  the operation and throw `TimeoutException`.
- Errors that reach clients carry a code and safe text. Log the exception (`TapException`, or the logger in the
  mapper) instead of copying `ex.Message`, which can expose internals.
- Read the content inside the operation; an option holding an `HttpResponseMessage` or a stream is never disposed.
- Pass the caller's `CancellationToken` through to every I/O call.
- EF Core saves work the same way: `Option.CatchWhenAsync(ct => db.SaveChangesAsync(ct), ex => ex switch { DbUpdateException { InnerException: <provider's unique-violation exception> } => Refuse.Conflict(...), _ => Option.None<DomainRefusal>() }, ct)`.
  The exception type and code depend on the provider (SQLite: `SqliteException { SqliteExtendedErrorCode: 2067 }`).
- EF Core lookups: for whole entities, `await query.FirstOrDefaultAsync(ct).SomeNotNullAsync(error)` is fine, because
  an entity row is never `null`. For projections that can be `null` or `0`, use `.Select(x => Option.Some(x)).FirstOrDefaultAsync(ct)`.

## Async rules
- Chain on tasks directly: `await FindAsync(id).MapAsync(u => u.Name).FilterAsync(n => n.Length > 0, () => error)`.
- The async methods follow TAP: a null argument throws from the call; delegate failures, null tasks and faulted or
  canceled tasks come through the returned task. They never turn exceptions into `None`; that is what `Catch` is for.

## Migrating from Optional 4.0 / Optional.Async
1. Packages: remove `Optional` and `Optional.Async`, add
   `<PackageReference Include="Tegl.Optional" Version="5.1.0" />` and target `net11.0`.
2. Namespaces: `Optional` → `Tegl.Optional`, `Optional.Async` → `Tegl.Optional.Async`, `Optional.Collections` →
   `Tegl.Optional.Collections`, `Optional.Linq` → `Tegl.Optional.Linq`, `Optional.Unsafe` → `Tegl.Optional.Unsafe`.
3. Replace `Option.Some<T, E>(x)` / `Option.None<T, E>(e)` with the conversions above, and `x == null ? None : Some`
   with `SomeNotNull`/`SomeNotNullAsync`.
4. Async errors changed: a null argument to a `Task<Option<...>>` method now throws from the call instead of
   faulting the task, and a throwing delegate in `MapAsync`/`FlatMapAsync` on an option now faults the task instead
   of throwing from the call. Check callers that relied on either.
5. `Optional.Utilities` (`Parse`, `Safe`) is gone: use the BCL `TryParse`, or `Option.Catch`.
6. `option is Option<int>` on an `Option<int>` no longer compiles: type patterns now test the contents.

## Before you finish
- Every file uses `Tegl.Optional.*` namespaces, and no code creates options with explicit type arguments unless `T` and `TError` match.
- No `ValueOrFailure`, `HasValue` + `Match(_ => throw ...)` sentinels, or `catch (Exception)` around I/O.
- No `ex.Message`/`ex.ToString()` in errors returned to callers.
- No option is computed and dropped (`Save(x);` or `await SaveAsync(x);` as a bare statement): the build reports
  these as `TEGLOPT001` (Tegl.Optional 5.1+). Handle the result. Write `_ =` only when dropping the error is really
  intended.
- Conditionals inside `FlatMap`/`Select` lambdas have a stated return type.
