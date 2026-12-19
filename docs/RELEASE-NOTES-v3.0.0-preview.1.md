# Cirreum.Result 3.0.0-preview.1 — Results Are C# Unions

The first preview of Cirreum.Result 3.0.0, the package's move to .NET 11. It is the first package of
the framework's .NET 11 move to preview, because every other package builds on it.

## What's in this preview

**`switch` on a result's cases (`net11.0`).** `Result<T>`, `Result` and `Optional<T>` are C# 15
unions, so a `switch` matches the case a result holds and the compiler warns when one is missing:

```csharp
var message = result switch {
    Order order => $"Placed {order.Id}",
    Exception error => error.Message,
};

var name = FindUser(id) switch {
    User user => user.DisplayName,
    None => "Unknown",
};
```

Matching allocates nothing. `Match`, `Switch` and the JSON wire shape are unchanged.

**`Optional<T>` names its empty state `None`.** `Empty` → `None`, `IsEmpty` → `IsNone`,
`onEmpty:` → `onNone:`, `errorIfEmpty:` → `errorIfNone:` — on every target framework.

**Targets `net10.0` and `net11.0`.** `net8.0` and `net9.0` are dropped (out of support). The union
surface exists only in the `net11.0` build; a `net10.0` consumer sees today's behaviour.

## What to try

- Replace a `Match` with a `switch` expression, and remove an arm to see the compiler name it.
- Look for `is IResult` on a value typed `Result` / `Result<T>` — on `net11.0` it now tests the case
  the result holds (see the migration guide).
- Inside a type that has its own `None` member, a `None =>` arm fails to compile with `CS0150`
  (the name binds to the member) — write `Cirreum.None =>` there.

## Compatibility

Breaking: see [MIGRATION-v3.md](MIGRATION-v3.md). This is a prerelease; the 3.0.0 surface may still
change before GA.

## See also

- [MIGRATION-v3.md](MIGRATION-v3.md)
- [CHANGELOG.md](CHANGELOG.md) — `[Unreleased]` collects every 3.0.0 change across the previews.
