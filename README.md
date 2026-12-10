# Tegl.Optional

[![CI](https://github.com/baodq97/tegl-optional/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/baodq97/tegl-optional/actions/workflows/ci.yml)
[![NuGet](https://img.shields.io/nuget/vpre/Tegl.Optional.svg)](https://www.nuget.org/packages/Tegl.Optional)
[![Downloads](https://img.shields.io/nuget/dt/Tegl.Optional.svg)](https://www.nuget.org/packages/Tegl.Optional)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)

A robust option/maybe type for C#: `Option<T>` and `Option<T, TException>`, with sync and async combinators
and C# pattern matching.

Tegl.Optional continues [Optional](https://github.com/nlkl/Optional) by Nils Lück, which has not been updated
since 2018, for modern .NET. The API is the same library, updated for .NET 11 and C# 15:

* `Option<T>` and `Option<T, TException>` are C# unions: match them with `switch` and let the compiler check
  that every case is handled
* Async combinators on `Task` (`MapAsync`, `FlatMapAsync`, `FilterAsync`, …) are included
* The core combinators and `foreach` do not allocate, and run 6–21× faster than Optional 4.0.0 ([benchmarks](docs/benchmarks.md))
* Nullable reference type annotations, Native AOT compatible, no dependencies

Coming from Optional 4.x? See the [migration guide](docs/MIGRATION.md) and the [changelog](CHANGELOG.md).

## What and Why?

Optional is a strongly typed alternative to null values that lets you:

* Avoid those pesky null-reference exceptions
* Signal intent and model your data more explicitly
* Cut down on manual null checks and focus on your domain

## Installation

```
dotnet add package Tegl.Optional
```

Requires .NET 11. Releases (NuGet package and a zip of the DLL, XML docs and symbols) are listed on
[GitHub Releases](https://github.com/baodq97/tegl-optional/releases).

## Quick start

```csharp
using Tegl.Optional;

Option<int> ParseAge(string text) =>
    int.TryParse(text, out var age) ? Option.Some(age) : Option.None<int>();

var message = ParseAge(input).Filter(age => age >= 18) switch
{
    int age => $"Welcome ({age})",
    None => "Adults only",   // omit this case and the compiler warns (CS8509)
};

Option<int, string> Divide(int x, int y) =>
    y == 0 ? "division by zero" : x / y;   // a string converts to the error case, an int to the value case

var text = Divide(10, 2) switch
{
    int quotient => $"{quotient}",
    string error => error,
};
```

## Core concepts

The core concept behind Optional is derived from two common functional programming constructs, typically referred to as a maybe type and an either type (referred to as `Option<T>` and `Option<T, TException>` in Optional).

Many functional programming languages disallow null values, as null-references can introduce hard-to-find bugs. A maybe type is a type-safe alternative to null values. 

In general, an optional value can be in one of two states: Some (representing the presence of a value) and None (representing the lack of a value). Unlike null, an option type forces the user to check if a value is actually present, thereby mitigating many of the problems of null values. `Option<T>` is a struct in Optional, making it impossible to assign a null value to an option itself.

Further, an option type is a lot more explicit than a null value, which can make APIs based on optional values a lot easier to understand. Now, the type signature will indicate if a value can be missing!

An either type is conceptually similar to a maybe type. Whereas a maybe type only indicates if a value is present or not, an either type contains an auxiliary value describing how an operation failed. Apart from this *exceptional* value, an either-type behaves much like its simpler counterpart.

Working with maybe and either types is very similar, and the description below will therefore focus on the maybe type, and only provide a quick summary for the either type.

Finally, Optional offers several utility methods that make it easy and convenient to work with both of the above described optional values.

## Usage

### Using the library

To use Optional simply import the following namespace:

```csharp
using Tegl.Optional;
```

A few auxiliary namespaces are provided:

```csharp
using Tegl.Optional.Async;       // MapAsync, FlatMapAsync, ... on Task<Option<T>>
using Tegl.Optional.Async.Linq;  // LINQ query syntax on Task<Option<T>>
using Tegl.Optional.Collections; // FirstOrNone, GetValueOrNone, Values, ...
using Tegl.Optional.Linq;        // LINQ query syntax support
using Tegl.Optional.Unsafe;      // Unsafe value retrieval
```

### Creating optional values

The most basic way to create optional values is to use the static `Option` class:

```csharp
var none = Option.None<int>();
var some = Option.Some(10);
```

For convenience, a set of extension methods are provided to make this a little less verbose:

```csharp
var none = 10.None(); // Creates a None value, with 10 determining its type (int)
var some = 10.Some();
```

Note that it is also allowed (but hardly recommended) to wrap null values in an Option instance:

```csharp
string nullString = null;
var someWithNull = nullString.Some();
```

To make it easier to filter away such null values, a specialized extension method is provided:

```csharp
string nullString = null;
var none = nullString.SomeNotNull(); // Returns None if original value is null
```

Similarly, a more general extension method is provided, allowing a specified predicate:

```csharp
string str = "abc";
var none = str.SomeWhen(s => s == "cba"); // Return None if predicate is violated
var none = str.NoneWhen(s => s == "abc"); // Return None if predicate is satisfied
```

Clearly, optional values are conceptually quite similar to nullables. Hence, a method is provided to convert a nullable into an optional value:

```csharp
int? nullableWithoutValue = null;
int? nullableWithValue = 2;
var none = nullableWithoutValue.ToOption();
var some = nullableWithValue.ToOption();
```

### Retrieving values

When retrieving values, Optional forces you to consider both cases (that is if a value is present or not).

Firstly, it is possible to check if a value is actually present:

```csharp
var hasValue = option.HasValue;
```

If you want to check if an option contains a specific value, you can use the `Contains` or `Exists` methods. The former checks if the optional contains a specified value, the latter if the contained value satisfies some predicate:

```csharp
var isThousand = option.Contains(1000);
var isGreaterThanThousand = option.Exists(val => val > 1000);
```

The most basic way to retrieve a value from an `Option<T>` is the following:

```csharp
// Returns the value if present, or otherwise an alternative value (10)
var value = option.ValueOr(10);
var value = option.ValueOr(() => SlowOperation());  // Lazy variant
```

In more elaborate scenarios, the `Match` method evaluates a specified function:

```csharp
// Evaluates one of the provided functions and returns the result
var value = option.Match(x => x + 1, () => 10); 

// Or written in a more functional'ish style (think pattern matching)
var value = option.Match(
  some: x => x + 1, 
  none: () => 10
);
```

There is a similar `Match` function to simply induce side-effects:

```csharp
// Evaluates one of the provided actions
option.Match(x => Console.WriteLine(x), () => Console.WriteLine(10)); 

// Or pattern matching'ish as before
option.Match(
  some: x => Console.WriteLine(x), 
  none: () => Console.WriteLine(10)
);
```

Finally, side-effect matching (that is matching without returning a value) can be carried out for each case separately:

```csharp
// Evaluated if the value is present
option.MatchSome(x => 
{
    Console.WriteLine(x)
});

// Evaluated if the value is absent
option.MatchNone(() => 
{
    Console.WriteLine("Not found") 
});
```

`MatchAsync` (in `Tegl.Optional.Async`) does the same with asynchronous handlers, and on a `Task<Option<T>>`, so an
async pipeline can end in a match without an extra `await (...)`:

```csharp
var text = await option.MatchAsync(
    some: async x => await RenderAsync(x),
    none: async () => "Not found");

var name = await FindUserAsync(id).MatchAsync(user => user.Name, () => "guest");

await FindUserAsync(id).MatchAsync(
    some: async user => await SendMailAsync(user),
    none: () => Task.CompletedTask);
```

Both handlers are synchronous or both asynchronous; mixing `async x => ...` with `() => 10` does not compile, so
write `async () => 10` instead.

### Retrieving values without safety

In some cases you might be absolutely sure that a value is present. Alternatively, the lack of a value might be fatal to your program, in which case you just want to indicate such a failure.

In such scenarios, Optional allows you to drive without a seatbelt. However, to stress the lack safety, another namespace needs to be imported:

```csharp
using Tegl.Optional.Unsafe;
```

When imported, values can be retrieved unsafely as:

```csharp
var value = option.ValueOrFailure();
var anotherValue = option.ValueOrFailure("An error message"); 
```

In case of failure an `OptionValueMissingException` is thrown.

Should you want to throw a custom Exception, the recommended approach is to simply use `.ValueOr()` alongside a throw expressions:

```csharp
var value = option.ValueOr(() => throw new InvalidOperationException("Something went wrong"));
```

In a lot of interop scenarios, it might be necessary to convert an option into a potentially null value. Once the Unsafe namespace is imported, this can be done relatively concisely as:

```csharp
var value = option.ValueOrDefault(); // value will be default(T) if the option is empty.
```

Similarly, it is possible to convert an option into to a nullable (insofar as the inner value is a value type):


```csharp
var nullable = option.ToNullable();
```

As a rule of thumb, such conversions should be performed only just before the nullable value is needed (e.g. passed to an external library), to minimize and localize the potential for null reference exceptions and the like. 

### Transforming and filtering values

A few extension methods are provided to safely manipulate optional values.

The `Or` function makes it possible to specify an alternative value. If the option is none, a some instance will be returned:

```csharp
var none = Option.None<int>();
var some = none.Or(10); // A some instance, with value 10
var some = none.Or(() => SlowOperation()); // Lazy variant
```

Similarly, the `Else` function enables you to specify an alternative option, which will replace the current one, in case no value is present. Notice, that both options might be none, in which case a none-option will be returned:

```csharp
var none = Option.None<int>();
var some = none.Else(10.Some()); // A some instance, with value 10
var some = none.Else(Option.None<int>()); // A none instance
var some = none.Else(() => Option.Some<int>()); // Lazy variant
```

The `Map` function transforms the inner value of an option. If no value is present none is simply propagated:

```csharp
var none = Option.None<int>();
var stillNone = none.Map(x => x + 10);

var some = 10.Some();
var somePlus10 = some.Map(x => x + 10);
```

The `FlatMap` function chains several optional values. It is similar to `Map`, but the return type of the transformation must be another optional. If either the resulting or original optional value is none, a none instance is returned. Otherwise, a some instance is returned according to the specified transformation:

```csharp
var none = Option.None<int>();
var stillNone = none.FlatMap(x => x.Some()); // Returns another Option<int>

var some = 10.Some();
var stillSome = some.FlatMap(x => x.Some()); 
var none = some.FlatMap(x => x.None()); // Turns empty, as it maps to none
```

`FlatMap` is useful in combination with methods that return optional values themselves:

```csharp
public static Option<Person> FindPersonById(int id) { ... }
public static Option<Hairstyle> GetHairstyle(Person person) { ... }

var id = 10;
var person = FindPersonById(id);
var hairstyle = person.FlatMap(p => GetHairstyle(p));
hairstyle.Match( ... );
```

In case you end up with a nested optional (e.g. `Option<Option<T>>`), you might flatten it by flatmapping it onto itself, but a dedicated `Flatten` function is offered for convenience:

```csharp
Option<Option<T>> nestedOption = ...
Option<T> option = nestedOption.Flatten(); // same as nestedOption.FlatMap(o => o)
```

Finally, it is possible to perform filtering. The `Filter` function returns none, if the specified predicate is not satisfied. If the option is already none, it is simply returned as is:

```csharp
var none = Option.None<int>();
var stillNone = none.Filter(x => x > 10);

var some = 10.Some();
var stillSome = some.Filter(x => x == 10);
var none = some.Filter(x => x != 10);
```

A recurring scenario, when working with null-returning APIs, is that of filtering away null values after a mapping. To ease the pain, a specific `NotNull` filter is provided:

```csharp
// Returns none if the parent node is null
var parent = GetNode()
    .Map(node => node.Parent)
    .NotNull(); 
```

### Enumerating options

An option implements `GetEnumerator`, allowing you to loop over the value, as if it was a collection with either a single or no elements.

```csharp
foreach (var value in option)
{
    Console.WriteLine(value);
}
```

As you might have noticed, this is a nice and lightweight alternative to `Match` in cases where you only want to do something if the value is present. Also, you should use this instead of the more verbose and unsafe combination of `option.HasValue` and `option.ValueOrFailure()`, which you might otherwise be tempted to try.

Notice, however, that options don't actually implement `IEnumerable<T>`, in order to not pollute the options with LINQ extension methods and the like. Although many LINQ methods share functionality similar to those offered by an option, they offer a more collection-oriented interface, and includes several unsafe functions (such as `First`, `Single`, etc).

Although options deliberately don't act as enumerables, you can easily convert an option to an enumerable by calling the `ToEnumerable()` method:

```csharp
var enumerable = option.ToEnumerable();
```

### Working with LINQ query syntax

Optional supports LINQ query syntax, to make the above transformations somewhat cleaner.

To use LINQ query syntax you must import the following namespace:

```csharp
using Tegl.Optional.Linq;
```

This allows you to do fancy stuff such as:

```csharp
var personWithGreenHair =
  from person in FindPersonById(10)
  from hairstyle in GetHairstyle(person)
  from color in ParseStringToColor("green")
  where hairstyle.Color == color
  select person;
```

In general, this closely resembles a sequence of calls to `FlatMap` and `Filter`. However, using query syntax can be a lot easier to read in complex cases.

### Combining independent results

Query syntax fits steps that depend on each other. When the results are independent, `Combine` passes
their values to a selector, or returns the first exceptional value in tuple order. The options may have
different value types, but share the exceptional type:

```csharp
Option<User, Error> user = (ParseName(form), ParseAge(form), ParseEmail(form)).Combine(
    (name, age, email) => new User(name, age, email));
```

`CombineAsync` (in `Tegl.Optional.Async`) does the same for tasks that are already running, so the work
happens in parallel:

```csharp
var profile = await (GetUserAsync(id, ct), GetOrdersAsync(id, ct)).CombineAsync(
    (user, orders) => new Profile(user, orders));
```

- Both take 2 to 4 options or tasks. For a tuple, use the selector `static (a, b) => (a, b)`.
- `CombineAsync` waits for every task, even after one returns an exceptional value, so nothing keeps running
  unobserved. A faulted task faults the result, with every input fault in tuple order, so `await` throws the first
  task's fault whichever failed first. Failing that, a
  canceled task cancels it. Failing that, the first exceptional value in tuple order wins.
- `Combine` allocates nothing of its own. Query syntax over the same options builds a closure per step.

### Equivalence and comparison

Two optional values are equal if the following is satisfied:

* The two options have the same type
* Both are none, both contain null values, or the contained values are equal

An option both overrides `object.Equals` and implements `IEquatable<T>`, allowing efficient use in both generic and untyped scenarios. The `==` and `!=` operators are also provided for convenience. In each case, the semantics are identical.

The generated hashcodes also reflect the semantics described above.

Further, options implement `IComparable<T>` and overload the corresponding comparison operators (`< > <= >=`). The implementation is consistent with the above described equality semantics, and comparison itself is based on the following rules:

* An empty option is considered less than a non-empty option
* For non-empty options comparison is delegated to the default comparer and applied on the contained value

### Options with exceptional values

As described above, Optional support the notion of an either type, which adds and exception value, indicating how an operation went wrong.

An `Option<T, TException>` can be created directly, just like the `Option<T>`. Unlike in this simple case, we need to specify potential exceptional values (and a lot of verbose type annotations - sorry guys):

```csharp
var none = Option.None<int, ErrorCode>(ErrorCode.GeneralError);
var some = Option.Some<int, ErrorCode>(10);

// These extension methods are hardly useful in this case,
// but here for consistency
var none = 10.None(ErrorCode.GeneralError);
var some = 10.Some<int, ErrorCode>();

string str = "abc";
var none = str.SomeWhen(s => s == "cba", ErrorCode.GeneralError);
var none = str.SomeWhen(s => s == "cba", () => SlowOperation()); // Lazy variant

string nullString = null;
var none = nullString.SomeNotNull(ErrorCode.GeneralError); 
var none = nullString.SomeNotNull(() => SlowOperation()); // Lazy variant

int? nullableWithoutValue = null;
int? nullableWithValue = 2;
var none = nullableWithoutValue.ToOption(ErrorCode.GeneralError);
var some = nullableWithValue.ToOption(ErrorCode.GeneralError);
var some = nullableWithValue.ToOption(() => SlowOperation()); // Lazy variant
```

Retrieval of values is very similar as well:

```csharp
var hasValue = option.HasValue;
var isThousand = option.Contains(1000);
var isGreaterThanThousand = option.Exists(val => val > 1000);

var value = option.ValueOr(10);
var value = option.ValueOr(() => SlowOperation()); // Lazy variant
var value = option.ValueOr(exception => (int)exception); // Mapped from exceptional value

// If the value and exception is of identical type, 
// it is possible to return the one which is present
var value = option.ValueOrException(); 
```

The `Match` methods include the exceptional value in the none-case:

```csharp
var value = option.Match(
  some: value => value + 1, 
  none: exception => (int)exception
);

option.Match(
  some: value => Console.WriteLine(value), 
  none: exception => Console.WriteLine(exception)
);

option.MatchSome(value => Console.WriteLine(value));
option.MatchNone(exception => Console.WriteLine(exception));
```

A `switch` works too (`int value => ..., ErrorCode error => ...`), except when the value and the exceptional value have the same type, as in `Option<string, string>`. C# unions match on types, so `string s` cannot tell the two cases apart: the `switch` compiles without a warning but throws `SwitchExpressionException` on the exceptional case. Use `Match` or `TryGetException` there, or a dedicated error type.

And again, when `Tegl.Optional.Unsafe` is imported, it is possible to retrieve the value without safety:

```csharp
var value = option.ValueOrFailure();
var anotherValue = option.ValueOrFailure("An error message"); 
var potentiallyNullValue = option.ValueOrDefault();
```

Values can be conveniently transformed using similar operations to that of the `Option<T>`. It is however important to note, that these transformations are all **short-circuiting**! That is, if an option is already none, the current exceptional value will remain, and not be replaced by any subsequent filtering. In this respect, this exceptional value is very similar to actual exceptions (hence the name).

```csharp
var none = Option.None<int, ErrorCode>(ErrorCode.GeneralError);
var some = none.Or(10);
var some = none.Or(() => SlowOperation()); // Lazy variant
var some = none.Or(exception = (int)exception); // Mapped from exceptional value
var some = none.Else(10.Some<int, ErrorCode>()); // A some instance with value 10
var some = none.Else(Option.None<int, ErrorCode>(ErrorCode.FatalError)); // A none instance carrying a ErrorCode.FatalError
var some = none.Else(() => 10.Some<int, ErrorCode>()); // Lazy variant
var some = none.Else(exception = Option.None<int, ErrorCode>(exception)); // Mapped from exceptional value

// Mapping

var none = Option.None<int, ErrorCode>(ErrorCode.GeneralError);
var stillNone = none.Map(x => x + 10);

var some = Option.Some<int, ErrorCode>(10);
var somePlus10 = some.Map(x => x + 10);

// Flatmapping

var none = Option.None<int, ErrorCode>(ErrorCode.GeneralError);
var stillNone = none.FlatMap(x => x.Some<int, ErrorCode>());

var some = Option.Some<int, ErrorCode>(10);
var stillSome = some.FlatMap(x => x.Some<int, ErrorCode>()); 
var none = some.FlatMap(x => x.None(ErrorCode.GeneralError));

Option<Option<int, ErrorCode>, ErrorCode> nestedOption = ...
Option<int, ErrorCode> option = nestedOption.Flatten();

// Filtering

var result = Option.Some<int, ErrorCode>(10)
    .Filter(x => true, ErrorCode.GeneralError) // Stil some
    .Filter(x => false, ErrorCode.GeneralError) // Now "GeneralError"
    .Filter(x => false, ErrorCode.IncorrectValue) // Still "GeneralError"
    .Filter(x => false, () => SlowOperation()); // Lazy variant

var result = Option.Some<string, ErrorCode>(null)
    .NotNull(ErrorCode.GeneralError) // Returns none if the contained value is null
    .NotNull(() => SlowOperation()); // Lazy variant
```

Enumeration works identically to that of `Option<T>`:

```csharp
foreach (var value in option)
{
    // Do something
}

var enumerable = option.ToEnumerable();
```

LINQ query syntax is supported, with the notable exception of the `where` operator (as it doesn't allow us to specify an exceptional value to use in case of failure):

```csharp
var optionalDocument =
  from file in user.GetFileFromDatabase()
  from document in FetchFromService(file.DocumentId)
  select document;

optionalDocument.Match(
    some: document => Console.WriteLine(document.Contents), 
    none: errorCode => Console.WriteLine(errorCode)
);
```

### Error handling

Options model *expected* outcomes: a missing value, or a known failure carried as an exceptional value.
Exceptions stay exceptions. No combinator catches them and turns them into `None` or an exceptional value
(only [`Option.Catch`](#exceptions-at-boundaries) does, for the types you name), following Scott Wlaschin's advice in
[Against Railway-Oriented Programming](https://fsharpforfunandprofit.com/posts/against-railway-oriented-programming/):
use results "only for *expected* control-flow, not for unexpected situations".

Async combinators in `Tegl.Optional.Async` follow the
[Task-based Asynchronous Pattern](https://learn.microsoft.com/dotnet/standard/asynchronous-programming-patterns/task-based-asynchronous-pattern-tap#exceptions):
a null argument throws `ArgumentNullException` from the call; anything else (a throwing delegate, a delegate
returning a null task, a faulted or canceled source task) is reported through the returned task, so it
surfaces when you await it.

```csharp
try
{
    var document = await user.GetFileAsync()
        .FlatMapAsync(file => FetchFromServiceAsync(file.DocumentId)); // may throw HttpRequestException
}
catch (HttpRequestException) { /* unexpected: handle or let it propagate */ }
```

### Exceptions at boundaries

Some exceptions are expected where code meets I/O: an HTTP call that fails, a file that is missing, text that
does not parse. `Option.Catch` and `Option.CatchAsync` turn the exceptions of one type you name into an
exceptional value; the type comes from the mapper's parameter, so no type arguments are needed:

```csharp
var fees = await Option.CatchAsync(
    ct => http.GetFromJsonAsync<Fee[]>(url, ct),
    (HttpRequestException ex) => new Error("Fees.Unavailable"),
    cancellationToken);                                    // Option<Fee[]?, Error>: a JSON null body is Some(null)

var port = Option.Catch(() => int.Parse(text, CultureInfo.InvariantCulture), (FormatException ex) => "not a number");
```

For several types or conditions, `CatchWhen` and `CatchWhenAsync` take a classifier: return the exceptional value
to handle an exception, or `None` to let it propagate unchanged.

```csharp
var response = await Option.CatchWhenAsync(ct => client.SendAsync(request, ct), ex => ex switch
{
    HttpRequestException { StatusCode: HttpStatusCode.NotFound } => new Error("NotFound"),
    HttpRequestException => new Error("Unavailable"),
    _ => Option.None<Error>(),
}, cancellationToken);
```

- **Only what you name is caught.** Anything else propagates (synchronously) or faults the task, unchanged.
- **Cancellation is never caught**, even with `Exception` as the type: an `OperationCanceledException` propagates
  or cancels the task. If the token is already canceled, the operation is not invoked. Only the exception itself is
  checked: a cancellation wrapped in another exception (the `AggregateException` from `task.Result` or `Wait()`)
  is an ordinary exception, so await tasks instead of blocking on them. An `HttpClient` timeout is
  an `OperationCanceledException` too; to treat it as an error, translate it inside the operation:

  ```csharp
  async Task<Fee[]?> GetFeesAsync(CancellationToken ct)
  {
      try { return await http.GetFromJsonAsync<Fee[]>(url, ct); }
      catch (TaskCanceledException ex) when (ex.InnerException is TimeoutException) { throw new TimeoutException("Fees timed out", ex); }
  }
  ```

- **Bugs in the mapper or classifier are not hidden:** if one throws, that exception propagates or faults the task.
- **Map to an error you can show.** Prefer a code and safe text to `ex.Message`, which can leak details;
  `(HttpRequestException ex) => ex` keeps the exception itself if you need it.
- The async versions follow the error contract above, and complete synchronously when the operation's task has.
  The mapper and classifier then run on the caller's thread; after a pending task, on any thread (the
  synchronization context is not captured), so keep them free of UI work.

### Interop between `Option<T>` and `Option<T, TException>`

To make interop between `Option<T>` and `Option<T, TException>` more convenient, several utility methods are provided for this purpose.

The most basic of such operations, is to simply convert between the two types:

```csharp
var some = Option.Some("This is a string");

// To convert to an Option<T, TException>, we need to tell which 
// exceptional value to use if the current option is none
var someWithException = some.WithException(ErrorCode.GeneralError);
var someWithException = some.WithException(() => SlowOperation()); // Lazy variant

// It is easy to simply drop the exceptional value
var someWithoutException = someWithException.WithoutException();
```

When flatmapping, it is similarly possible to flatmap into a value of the other type:

```csharp
// The following flatmap simply ignores the new exceptional value
var some = Option.Some("This is a string");
var none = some.FlatMap(x => x.None(ErrorCode.GeneralError));

// The following flatmap needs an explicit exceptional value 
// as a second argument
var some = Option.Some<string, ErrorCode>("This is a string");
var none = some.FlatMap(x => Option.None<string>(), ErrorCode.GeneralError);
var none = some.FlatMap(x => Option.None<string>(), () => SlowOperation()); // Lazy variant
```

### Working with collections

Optional provides a few convenience methods to ease interoperability with common .NET collections, and improve null safety a bit in the process. They live in the `Tegl.Optional.Collections` namespace:

```csharp
using Tegl.Optional.Collections;
```

LINQ provides a lot of useful methods when working with enumerables, but methods such as `FirstOrDefault`, `LastOrDefault`, `SingleOrDefault`, and `ElementAtOrDefault`, all return null (more precisely `default(T)`) to indicate that no value was found (e.g. if the enumerable was empty). Optional provides a safer alternative to all these methods, returning an option to indicate success/failure instead of nulls. As an added benefit, these methods work unambiguously for non-nullable/structs types as well, unlike their LINQ counterparts. 

```csharp
var option = values.FirstOrNone();
var option = values.FirstOrNone(v => v != 0);
var option = values.LastOrNone();
var option = values.LastOrNone(v => v != 0);
var option = values.SingleOrNone();
var option = values.SingleOrNone(v => v != 0);
var option = values.ElementAtOrNone(10);
```

(Note that unlike `SingleOrDefault`, `SingleOrNone` never throws an exception but returns None in all "invalid" cases. This slight deviation in semantics was considered a safer alternative to the existing behavior, and is easy to work around in practice, if the finer granularity is needed.)

Optional provides a safe way to retrieve values from a dictionary:

```csharp
var option = dictionary.GetValueOrNone("key");
```

`GetValueOrNone` behaves similarly to `TryGetValue` on an `IDictionary<TKey, TValue>` or `IReadOnlyDictionary<TKey, TValue>`, but actually supports any `IEnumerable<KeyValuePair<TKey, TValue>>` (falling back to iteration, when a direct lookup is not possible).

Another common scenario, is to perform various transformations on an enumerable and ending up with a sequence of options (e.g. `IEnumerable<Option<T>>`). In many cases, only the non-empty options are relevant, and as such Optional provides a convenient method to flatten a sequence of options into a sequence containing all the inner values (whereas empty options are simply thrown away):

```csharp
var options = new List<Option<int>> { Option.Some(1), Option.Some(2), Option.None<int>() };
var values = option.Values(); // IEnumerable<int> { 1, 2 }
```

When working with a sequence of `Option<T, TException>` a similar method is provided, as well a way to extract all the exceptional values:

```csharp
var options = GetOptions(); // IEnumerable<Option<int, string>> { Some(1), None("error"), Some(2) }
var values = options.Values(); // IEnumerable<int> { 1, 2 }
var exceptions = options.Exceptions(); // IEnumerable<string> { "error" }
```

To get both, `Partition` enumerates the source once and returns two lists, each in source order:

```csharp
var (values, exceptions) = options.Partition(); // ([1, 2], ["error"])
```

To keep the values only if *every* option has one, use `Sequence`, or `Traverse` to map and combine in one step. They stop at the first empty or exceptional option, without enumerating the rest, and return it:

```csharp
Option<IReadOnlyList<int>, string> all = options.Sequence();             // None("error")
Option<IReadOnlyList<Copy>, Refusal> copies = recipients.Traverse(MakeCopy);
Option<IReadOnlyList<Copy>, Refusal> saved = await recipients.TraverseAsync(r => MakeCopyAsync(r, ct)); // one at a time
```

### Side effects and lookups in a pipeline

`Tap` runs an action on the value and returns the option unchanged, so a chain does not have to be broken for logging or saving; `TapNone` (`TapException` for `Option<T, TException>`) does the same on the other side. Asynchronous actions go to `TapAsync`, in `Tegl.Optional.Async`; passing an `async` lambda to `Tap` is a compile error rather than a task nobody awaits. A lambda returning a `ValueTask` is not caught (it binds to the `Action` overloads, of `Tap` and of `TapAsync` on a task, and is dropped); enable analyzer [CA2012](https://learn.microsoft.com/dotnet/fundamentals/code-analysis/quality-rules/ca2012), for example with `<AnalysisMode>Recommended</AnalysisMode>`, to have it reported:

```csharp
var order = await LoadOrderAsync(id)                  // Task<Option<Order, Refusal>>
    .FlatMapAsync(o => lifecycle.AdvanceAsync(o, step))
    .TapAsync(_ => db.SaveChangesAsync())
    .TapExceptionAsync(refusal => log.LogWarning("Refused: {Refusal}", refusal));
```

`SomeNotNullAsync` (reference types) and `ToOptionAsync` (nullable value types) turn an awaited lookup into an option, for `Task` and `ValueTask`:

```csharp
var user = await db.Users.FindAsync(id).SomeNotNullAsync(Refuse.Missing());   // Option<User, Refusal>
var age = await GetAgeAsync(id).ToOptionAsync();                              // Option<int>
```

`TryGetValue` and `TryGetException` read an option the `Try` way:

```csharp
if (result.TryGetException(out var refusal)) return Problem(refusal);
```

### EF Core lookups

Entity Framework Core needs no extra package. Project each row into `Some` and let `FirstOrDefaultAsync` do the rest: `default(Option<T>)` is `None`, so no row gives `None`, and a row gives `Some`, even when its value is `null` or `0`:

```csharp
Option<Order> order = await db.Orders.Where(o => o.Id == id).Select(o => Option.Some(o)).FirstOrDefaultAsync(ct);
Option<int> count = await db.Items.Where(i => i.Id == id).Select(i => Option.Some(i.Count)).FirstOrDefaultAsync(ct); // Some(0) for a row with 0
```

EF Core sends the same SQL as for a plain `FirstOrDefaultAsync` (one command, `LIMIT 1`), with `Include`, `OrderBy` and `AsNoTracking` as usual. Two shortcuts look the same but are not:

- `(await query.FirstOrDefaultAsync()).SomeNotNull()` turns a row whose value is `null` (or `0`, for `int?` projections) into `None`.
- `query.Take(1)` and reading the first row yourself works, but EF Core logs `RowLimitingOperationWithoutOrderByWarning` for every query without `OrderBy`.

To use it in many places, add a small extension to your application (it must live where EF Core is referenced):

```csharp
public static class OptionQueryableExtensions
{
    public static Task<Option<T>> FirstOrNoneAsync<T>(this IQueryable<T> source, CancellationToken ct = default)
        => source.Select(x => Option.Some(x)).FirstOrDefaultAsync(ct);

    public static Task<Option<T>> FirstOrNoneAsync<T>(this IQueryable<T> source, Expression<Func<T, bool>> predicate, CancellationToken ct = default)
        => source.Where(predicate).Select(x => Option.Some(x)).FirstOrDefaultAsync(ct);
}
```

Primary-key lookups use `await db.Orders.FindAsync(id).SomeNotNullAsync()`. Checked with EF Core 11 and SQLite. A query that ends inside a helper method such as the one above is not precompiled, so it does not run under EF Core's experimental NativeAOT support.

For whole entities, `await query.FirstOrDefaultAsync(ct).SomeNotNullAsync(Refuse.Missing())` is also correct, and shorter: an entity row is never `null`, so `null` can only mean "no row". The caveat above applies to projections whose value can itself be `null` or `0`.

Saving can fail with expected errors as well. Catch them where the call is made with `Option.CatchWhenAsync` (see [Exceptions at boundaries](#exceptions-at-boundaries)). The classifier picks the database errors that are refusals and rethrows everything else. The error code depends on the provider; this one is SQLite's unique-constraint code:

```csharp
db.Products.Add(product);
return await Option.CatchWhenAsync(
        ct => db.SaveChangesAsync(ct),
        ex => ex switch
        {
            DbUpdateException { InnerException: SqliteException { SqliteExtendedErrorCode: 2067 } } => Refuse.Conflict("Product.Duplicate"),
            _ => Option.None<DomainRefusal>(), // anything else is rethrown unchanged
        },
        ct)
    .MapAsync(_ => product.Id);                 // Task<Option<int, DomainRefusal>>
```

After a failed `SaveChangesAsync`, the context still tracks the rejected entity: dispose the context, or detach the entity, before reusing it.

### Union error types

A C# 15 union makes a good error type: `union DomainRefusal(DomainInvalid, DomainConflict, RecordMissing)`. Callers can `switch` over its cases. One rule applies to it. A case does not convert to the option on its own: `return new RecordMissing();` in a method that returns `Option<T, DomainRefusal>` is error CS0029 (CS1503 as an argument). Getting there takes two user-defined conversions, case → `DomainRefusal` → option, and C# applies only one. Convert to the union first, or let a factory do it:

```csharp
public static class Refuse
{
    public static DomainRefusal Missing(string code) => new RecordMissing(code);   // the conversion happens here, once
}

return Refuse.Missing("Product.NotFound");                // DomainRefusal converts to Option<T, DomainRefusal>
return (DomainRefusal)new RecordMissing("Product.NotFound"); // the same with a cast
```

A class hierarchy (an abstract record and its derived records) has no such rule: `return new ProductMissing();` converts directly.

### At the edge: HTTP endpoints

Unwrap an option once, where it leaves the application, with one `switch` into ASP.NET Core's `TypedResults`. The handler's return type lists every response, so OpenAPI documents them, and the compiler checks that the `switch` covers every case:

```csharp
app.MapGet("/products/{sku}", async Task<Results<Ok<ProductDto>, NotFound, Conflict<string>>> (string sku, ProductQueries products, CancellationToken ct) =>
    await products.GetAsync(sku, ct) switch
    {
        ProductDto dto => TypedResults.Ok(dto),
        DomainRefusal refusal => refusal switch
        {
            RecordMissing => TypedResults.NotFound(),
            DomainConflict conflict => TypedResults.Conflict(conflict.Code),
        },
    });
```

Map each refusal to a status code and safe text (a code, not an exception message). If many endpoints share the mapping, put it in one method.

### Options in tests

Assert on an option without `ValueOrFailure`, so that a failing test names the error it got. Two small helpers cover most tests, whatever the test framework:

```csharp
public static class Outcomes
{
    public static T Accepted<T, TError>(Option<T, TError> option) =>
        option.TryGetValue(out var value) ? value : throw new InvalidOperationException($"Expected a value, got {option}");

    // Written for the union, not for a generic TError: see below.
    public static TCase Refused<TCase, T>(Option<T, DomainRefusal> option) =>
        option.TryGetException(out var refusal) && refusal is TCase @case
            ? @case
            : throw new InvalidOperationException($"Expected {typeof(TCase).Name}, got {option}");
}

var product = Outcomes.Accepted(await products.GetAsync("SKU-1", ct));
var missing = Outcomes.Refused<RecordMissing, ProductDto>(await products.GetAsync("nope", ct));
```

`Refused` takes the union type itself (`DomainRefusal`), not a generic `TError`. A C# 15 union is a struct, and a type test sees its case only when the compiler knows the value is a union. Through a generic `TError`, `error is RecordMissing` tests the union struct itself, so it is always `false`.

For a whole option, `Assert.AreEqual(Option.Some<int, Error>(3), result)` works too: options compare by value.

## Analyzers

The package includes a Roslyn analyzer, which runs in `dotnet build` and in the IDE of every project that references `Tegl.Optional` directly. It needs a C# compiler from Roslyn 5.0 or later: the .NET 10 SDK, or Visual Studio 2026.

Analyzers don't flow through references. A project that gets `Tegl.Optional` only through another project or package compiles against it, but doesn't run the analyzer: NuGet's default `PrivateAssets` includes `analyzers`. Reference the package in each project, or once in the shared project that the others reference, with the analyzer assets passed on:

```xml
<PackageReference Include="Tegl.Optional" Version="5.1.0" PrivateAssets="none" />
```

| ID | Severity | Reports |
|---|---|---|
| `TEGLOPT001` | Warning | A statement that computes an option, or a `Task`/`ValueTask` of one, and drops it |

A dropped `Option<T, TException>` loses its error, the same way an ignored exception would:

```csharp
repository.Save(order);                 // TEGLOPT001: the refusal is lost
await repository.SaveAsync(order, ct);  // TEGLOPT001: awaited, still dropped
repository.Save(order).Tap(log);        // TEGLOPT001: Tap returns the option, which is dropped

var saved = repository.Save(order);     // fine: handled below
_ = repository.Save(order);             // fine: dropped on purpose
```

The rule keys on the type, not on method names, so it covers your own methods, awaited calls, `?.` calls and lambdas passed as an `Action`.

To change its severity, use `.editorconfig`:

```ini
[*.cs]
dotnet_diagnostic.TEGLOPT001.severity = error   # or: suggestion, none

[tests/**.cs]
dotnet_diagnostic.TEGLOPT001.severity = none    # e.g. tests that call a method only for its side effects
```

## AI coding agents

A [Claude Code](https://code.claude.com) skill teaches an agent the Tegl.Optional 5 idioms that models trained on
Optional 4.0 get wrong:
- the namespaces;
- union conversions;
- `Catch` at I/O boundaries;
- `Combine`;
- the async error rules;
- the migration.

Install it from this repository:

```bash
claude plugin marketplace add baodq97/tegl-optional
claude plugin install tegl-optional@tegl-optional
```

The NuGet package also contains the skill, at `skills/tegl-optional/SKILL.md`. Agents that follow the .NET package
skills convention can read it from there. To make sure an agent uses it, add one line to the project's `CLAUDE.md`
or `AGENTS.md`:

```text
This project uses Tegl.Optional 5 (not Optional 4.0). Use the tegl-optional skill when writing or changing code that uses options.
```

See [plugins/tegl-optional](plugins/tegl-optional/README.md) for details and the eval suite.

## License and credits

MIT, see [LICENSE](LICENSE). Tegl.Optional is based on [Optional](https://github.com/nlkl/Optional),
copyright (c) 2014 Nils Lück, and keeps its API and design.
