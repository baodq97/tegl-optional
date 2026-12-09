# Migrating from Optional to Tegl.Optional

This guide covers upgrading from **Optional 4.x** (or `5.0.0-alpha`) to **Tegl.Optional 5.0**.
The API is the same library continued, so most code only needs the package and namespace change.
The full list of changes is in the [changelog](../CHANGELOG.md).

## 1. Requirements

Tegl.Optional targets **.NET 11**. Projects on .NET Framework, .NET Standard or older .NET versions must stay
on Optional 4.x.

## 2. Package and namespaces

```xml
<!-- before -->
<PackageReference Include="Optional" Version="4.0.0" />
<PackageReference Include="Optional.Async" Version="..." />
<!-- after (Optional.Async is included) -->
<PackageReference Include="Tegl.Optional" Version="5.0.0-preview.1" />
```

Replace the namespace prefix everywhere:

| Before | After |
|---|---|
| `using Optional;` | `using Tegl.Optional;` |
| `using Optional.Async;` | `using Tegl.Optional.Async;` |
| `using Optional.Linq;` | `using Tegl.Optional.Linq;` |
| `using Optional.Collections;` | `using Tegl.Optional.Collections;` |
| `using Optional.Unsafe;` | `using Tegl.Optional.Unsafe;` |

For example: `rg -l 'using Optional' | xargs sed -i 's/using Optional/using Tegl.Optional/'`, and the same for
fully qualified names (`Optional.Option<T>`).

## 3. Rebuild everything that uses options

`GetEnumerator()` and `NotNull()` changed shape (see the changelog). Code that calls them still compiles, but
libraries compiled against Optional must be recompiled against Tegl.Optional, which the package rename forces
anyway.

## 4. Review comparisons with plain values

Options are now C# unions, so a value converts implicitly to an option. This makes some comparisons compile,
or behave, differently:

```csharp
var option = Option.Some(5);

option.Equals(5);          // before: false (Equals(object), an int is not an option)
                           // now:    true  (5 converts to Some(5))
option.Equals((object)5);  // false, as before: the conversion does not apply to object
option == 5;               // before: compile error; now: true
```

Search for `.Equals(` calls on options whose argument is not an option, and check the intent. To compare the
contents explicitly, use `option.Contains(5)`.

## 5. Type patterns on options

Patterns now look inside the option. A type pattern for the option's own type no longer compiles when the
static type is already that option:

```csharp
Option<int> option = ...;
if (option is Option<int>) { }   // now: error CS8121
if (option.HasValue) { }         // check presence instead
if (option is int value) { }     // or match the contents
```

Patterns on `object` (e.g. `boxed is Option<int> o`) work as before.

## 6. Optional.Utilities

`Optional.Utilities` (`Parse`, `Safe`) is not part of Tegl.Optional. Replace calls with the BCL `TryParse`
methods, for example:

```csharp
// before: Parse.ToInt(text)
int.TryParse(text, out var number) ? Option.Some(number) : Option.None<int>();
```

## 7. Optional: adopt the new features

None of these are required, but they replace common workarounds:

- `switch` instead of `Match` when you want the compiler to check that both cases are handled:
  `var text = option switch { int value => $"{value}", None => "none" };`
- `Option<int, string> result = "error";` instead of `Option.None<int, string>("error")`.
- `value.SomeNotNull()` on a `string?` now gives an `Option<string>` without a null-forgiving operator.
