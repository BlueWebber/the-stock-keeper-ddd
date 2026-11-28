# The results framework: what it does, and why it's custom

This folder holds a small results library. Every rule, use case and parser returns a `Result` instead of
throwing, and one writer at the edge turns it into the HTTP response. The rules it enforces are listed and numbered
in `Rules.cs` (R1–R20). Each line of code that enforces one is tagged with its number, for example `// R8`.

## The problem it solves

A form posts an invoice with three lines. Line 1 has a negative discount, and lines 2 and 3 name products that
don't exist. The clerk should see every problem next to the field that caused it, in one response, with the right
status code. Without a framework, handling this means one of these:

- throwing on the first problem, so the clerk fixes one error per round trip;
- hand-built `Dictionary<string, List<string>>` error bags, with the field names and status codes chosen ad hoc in
  every handler;
- validation duplicated in a validator class, separate from the domain rules it is meant to mirror.

## What a handler looks like

```csharp
var parsed = Result.Collect(
    PersonName.Create(command.Name).Under(nameof(command.Name)),
    Result.Optional(command.Email, PersonEmail.Create).Under(nameof(command.Email)),
    PersonRole.From(command.Role).Under(nameof(command.Role))
);
if (parsed is not Success values)
{
    return parsed.GetFailure();          // every field's failures, together
}

var name = values.GetResult<PersonName>(nameof(command.Name));   // typed, already validated
```

- **The domain owns the rules.** Value-object factories (`PersonName.Create`, `Money.Of`) and aggregate factories
  (`Invoice.CreateSale`) return `Result<T>`. That is the only validation there is, so it can't drift from the domain.
- **The use case decides where each failure belongs.** `.Under(field)` puts it on a form field. `.AsGeneral()` makes
  it a page-level error. The domain never knows field names (R2).
- **There's one exit.** The controller calls `result.ToProblem(this)`, and every error response has the same shape.

## What the client gets

These are real responses from `POST /invoices/sales`:

```json
422  { "errors": { "lines.1.discount": [{ "code": "money.negative" }] } }
404  { "errors": { "lines.2.product": [{ "code": "product.notFound" }],
                   "lines.3.product": [{ "code": "product.notFound" }] } }
422  { "errors": { "lines.3.product": [{ "code": "product.duplicate", "parameters": { "firstLine": 1 } }] } }
409  { "generalErrors": [{ "code": "invoice.staleDraft", "parameters": { "lastIssued": 13 } }] }
```

- **Codes, not messages.** The frontend owns the wording and any translation. Parameters (`firstLine`, `max`) let it
  write "already on line 1" without parsing text (R12).
- **The status code comes from the kind of failure.** The kinds are `Rejected` 422, `NotFound` 404, `Conflict` 409
  and `Unavailable` 503. A handler never picks a status code itself (R10).

## Mistakes it catches

These are mistakes that a hand-rolled error bag would let through silently.

| Mistake | What happens |
|---|---|
| Forgot `.Under(...)`, so the error has no field and isn't page-level either | throws in `Collect` (R8); a logged 500 at the edge (R19) |
| Two values collected under one name | throws (R9) |
| Read a value under the wrong name or type | throws (R15) |
| Mixed a 404 and a 422 in one response | throws (R10): the handler must decide which comes first |

The most important rule is **R1**: these checks throw whether or not validation fails. So the happy-path test
already finds a forgotten `Under` on a field that only fails rarely. The bug doesn't wait until that field fails in
production.

## Why not an existing library

- **Exceptions for validation:** they stop at the first problem, they're invisible in signatures, and they mix
  expected outcomes with bugs. Here, an exception always means a bug.
- **FluentResults / ErrorOr:** good libraries, but neither has field paths, placement checks or merging of nested
  failures (`lines.3.product`). That's the part that took the work, and the part every endpoint here needs.
- **FluentValidation:** validates the request DTO, which duplicates the domain's rules in a second place.

## Costs, honestly

- **It's ours to maintain.** It's about twenty small files, one type per file, and the rules are in `Rules.cs`.
- **The syntax takes learning:** `is not Success<T> { Content: var x }`, `Collect`, `GetResult<T>(name)`.
- **Values are read back by name (`GetResult<T>("Name")`).** Getting a name wrong fails at runtime, not at compile
  time (R15 makes it throw on every run, not only when something fails). A typed `Collect` returning a tuple would
  fix this, and it's under consideration.
- **It uses C# 15 unions (`[Union]`)**, so it needs .NET 11.
