# Migrating to Cirreum.Result v3.0.0 (from v2.x)

## Why v3

C# 15 (.NET 11) adds unions, and a result is a union by nature: it holds a value or an error, never
both. v3 makes `Result<T>`, `Result` and `Optional<T>` C# unions in the `net11.0` build, so a
`switch` matches the case a result holds and the compiler checks that every case is handled:

```csharp
var message = result switch {
    Order order => $"Placed {order.Id}",
    Exception error => error.Message,
};
```

The types themselves do not change shape — same struct, same factories, same `Match` / `Switch`,
same JSON. What breaks is small:

- `Optional<T>` names its empty state `None` everywhere (it was `Empty` / `IsEmpty`), so an empty
  optional is created, tested and matched with one word.
- `net8.0` and `net9.0` are no longer targeted (both are out of support).
- On `net11.0`, one pattern form changes meaning silently (below).

## Breaking Changes — Find/Replace Table

| v2.x | v3.0.0 | Why |
|---|---|---|
| `Optional<T>.Empty` | `Optional<T>.None` | One name for the empty state: created with `None`, tested with `IsNone`, matched with `None =>`. |
| `optional.IsEmpty` | `optional.IsNone` | Same. |
| `Match(onValue: …, onEmpty: …)` | `Match(onValue: …, onNone: …)` | Parameter renamed; positional calls need no change. |
| `Switch(onValue: …, onEmpty: …)` | `Switch(onValue: …, onNone: …)` | Same. |
| `ToResult(errorIfEmpty: …)` | `ToResult(errorIfNone: …)` | Same. |
| `optional.ToString()` → `"IsEmpty"` | → `"None"` | Follows the rename. |
| Targeting `net8.0` / `net9.0` | `net10.0` or `net11.0` | Both frameworks are out of support. |

`Empty` and `IsEmpty` on `SliceResult<T>`, `CursorResult<T>` and `PagedResult<T>` are **unchanged** —
there they mean "a page with no items", a different idea.

### The silent change on `net11.0`

On a union, a type pattern tests the **case the union holds**, not the struct. A failed result
holds an `Exception`, so:

| Expression (static type `Result` or `Result<T>`) | v2.x / `net10.0` | `net11.0` |
|---|---|---|
| `result is IResult { IsSuccess: false }` | `true` | **`false`** |
| `(object)result is IResult { IsSuccess: false }` | `true` | `true` |
| `result is { IsSuccess: false }` (property pattern) | `true` | `true` |
| generic `TResult : IResult`, `r is { IsSuccess: false }` | `true` | `true` |

The compiler does not warn. Test the outcome with `IsSuccess` / `IsFailure`, or match the cases
(`Exception e => …`). No code in the Cirreum framework uses the affected form.

### `default` in a `switch`

An uninitialized `default(Result<T>)` holds no case. A `switch` on it throws
`SwitchExpressionException`; `Match` keeps treating it as a failure with a null error. No factory,
conversion or deserialization produces one — it only comes from an uninitialized field or array
slot. A `switch` needs no `null` arm.

## New Capabilities

- **`switch` on a result's cases** (`net11.0`), with exhaustiveness checking — omit a case and the
  compiler warns `CS8509` naming it:
  ```csharp
  var status = SaveUser(user) switch {
      Unit => "Saved",
      ArgumentException error => $"Invalid: {error.Message}",
      Exception error => error.Message,
  };

  var name = FindUser(id) switch {
      User user => user.DisplayName,
      None => "Unknown",
  };
  ```
- Matching allocates nothing, including for value types (`Result<int>`, `Optional<int>`).
- `await` works in the arms of a `switch` expression inside an `async` method.
- A value converts to an `Optional<T>` implicitly on `net11.0` (`Optional<string> o = name;`); a
  null value gives `None`.

## Migration Walkthrough

1. Move the project to `net10.0` or `net11.0` if it targets `net8.0` / `net9.0`.
2. Update the package reference to `3.0.0`.
3. Build. The compiler flags every rename:
   - `Optional<T>.Empty` → `Optional<T>.None`, `.IsEmpty` → `.IsNone`.
   - Named arguments `onEmpty:` → `onNone:`, `errorIfEmpty:` → `errorIfNone:`.
4. If anything compares an optional's `ToString()` to `"IsEmpty"`, change it to `"None"`.
5. On `net11.0`, search for `is IResult` and `is IResult<` applied to a value whose static type is
   `Result` or `Result<T>`, and replace with `IsSuccess` / `IsFailure` or a case match.
6. Optional: replace `Match` / `Switch` calls with `switch` expressions where that reads better.
   Both styles stay supported.

## What Didn't Change

- The struct layout, the factories (`Success`, `Fail`, `For`, `From`), the implicit conversions,
  `IResult` / `IResult<T>`, `Value` (still `T?`), `Match` / `Switch`, `Map`, `Then`, `Ensure`, and the
  full async-extension surface.
- The JSON wire shape: a success is `{ "isSuccess": true, "value": … }`, an empty optional is `null`.
- `net10.0` consumers see no change in behaviour; the `Optional<T>` renames are their only edit.

## Downstream Package Impact

`Cirreum.Result` is a foundational package, so consumers that pin it move to `3.0.0`. Within the
Cirreum framework this rides the .NET 11 wave: `Cirreum.Contracts` re-pins, and the rest follow
transitively. Framework code that uses `Optional<T>.Empty` or `IsEmpty` needs the rename; none was
found outside this package.
