# The results framework: what it does, and why it's custom

This folder holds a small results library. Every rule, use case and parser returns a `Result` instead of
throwing, and one writer at the edge turns it into the HTTP response. The rules it enforces are listed and numbered
in `Rules.cs` (R1–R20). Each line of code that enforces one is tagged with its number, for example `// R8`.

## First, what a union type is

A union type is a value that is **exactly one of a fixed list of cases**, each with its own data. TypeScript
developers know it as a discriminated union:

```ts
type Result<T> = { ok: true; value: T } | { ok: false; errors: Issue[] };
```

C# 15 adds them to the language with `[Union]`. This library declares three:

```csharp
[Union] public sealed record Result<T>  // Success<T> | Failure
[Union] public sealed record Result     // Success    | Failure      (a check: no value)
[Union] public sealed record Failure    // Rejected | NotFound | Conflict | Unavailable
```

You read one by pattern matching, and the compiler knows the full list of cases:

```csharp
public Failure Under(string name) =>
    this switch
    {
        Rejected rejected => rejected.Under(name),
        NotFound notFound => notFound.Under(name),
        Conflict conflict => conflict.Under(name),
        Unavailable unavailable => unavailable.Under(name),
        // no `_ =>` default needed: these are all the cases there are
    };
```

### Why that's better than the usual alternatives

| Usual way | Its problem | With a union |
|---|---|---|
| `(bool Ok, T? Value, string? Error)` | Invalid states can be written: `Ok` with no value, or both a value and an error. | A result is a success **or** a failure, never both and never neither. |
| A base class `ResultBase` with subclasses | It's open: anyone can add a subclass, so every `switch` needs a `default` branch that "can't happen". | The list is closed, so the compiler checks that a `switch` covers every case. |
| Exceptions | The signature doesn't say a method can fail, and callers forget the `catch`. | `Result<Money> Of(decimal)` says it can fail, and the value can't be read without handling the failure. |
| Returning `null` | A null doesn't say *why* it failed. | Every failure carries its kind and its reasons. |

The closed list paid off here already. When `Unavailable` (503) was added as a fourth failure kind, the compiler
warned (CS8509) at every `switch` that didn't handle it yet. Nothing had to be found by searching.

## The problem it solves

A form posts an invoice with three lines. Line 1 has a negative discount, and lines 2 and 3 name products that
don't exist. The clerk should see every problem next to the field that caused it, in one response, with the right
status code. Without a framework, handling this means one of these:

- throwing on the first problem, so the clerk fixes one error per round trip;
- hand-built `Dictionary<string, List<string>>` error bags, with the field names and status codes chosen ad hoc in
  every handler;
- validation duplicated in a validator class, separate from the domain rules it is meant to mirror.

## What the code looks like

### 1. A single result: one value that may fail

The domain returns a `Result<T>`. The caller pattern-matches it directly, with no collecting (R20):

```csharp
// Domain: Money.cs
public static Result<Money> Of(decimal amount)
{
    if (amount < 0m)
    {
        return new Rejected(MoneyErrors.Negative);
    }
    if (decimal.Round(amount, 2) != amount)
    {
        return new Rejected(MoneyErrors.FractionOfPiastre);
    }
    return new Success<Money>(new Money(amount));
}
```

```csharp
// Application: IssueSale.cs, loading the customer
var personFound = await personRepository.FindByIdAsync(personId, ct);   // Result<Person>

if (personFound is not Success<Person> { Content: var person })
{
    return personFound.Under(nameof(command.Counterparty)).GetFailure();   // 404 at "counterparty"
}

// from here on, `person` is a Person: loaded, not null
```

`person` only exists inside the success case, so the code can't use a customer that wasn't found.

### 2. Several fields at once, including an optional one

```csharp
// Application: RegisterPerson.cs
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

### 3. Many collects, nested: an invoice header and its lines

Every line is parsed, looked up and built, and a failing line doesn't stop the others. Failures pile up by kind,
because a 422 and a 404 can't share one response (R10), so the handler decides which wins:

```csharp
// Application: IssueSale.cs (shortened)
var header = Result.Collect(
    PersonId.From(command.Counterparty).Under(nameof(command.Counterparty)),
    IssueDateUtc(command.IssueDate).Under(nameof(command.IssueDate))
);
if (header is not Success parsed)
{
    return header.GetFailure();                        // a header failure returns alone
}

var rejecteds = Result.Collect();                      // an empty collect: success, grows as lines fail
var notFounds = Result.Collect();

foreach (var (index, line) in command.Lines.Index())
{
    var parse = Result.Collect(
        Money.Of(line.Discount).Under(nameof(line.Discount)),
        ProductId.From(line.Product).Under(nameof(line.Product))
    );
    if (parse is not Success lineValues)
    {
        rejecteds = Result.Collect(rejecteds, OnLine(parse.GetFailure(), index));   // under "1", "2", ...
        continue;
    }

    var found = await productRepository.FindByIdAsync(lineValues.GetResult<ProductId>(nameof(line.Product)), ct);
    if (found is not Success<Product> { Content: var product })
    {
        notFounds = Result.Collect(notFounds, OnLine(found.Under(nameof(line.Product)).GetFailure(), index));
        continue;
    }
    // ... build the line with the domain's rules; a refusal joins `rejecteds` too
}

if (rejecteds is Failure rejected) return rejected.Under(nameof(command.Lines));   // 422s first
if (notFounds is Failure notFound) return notFound.Under(nameof(command.Lines));   // then 404s
```

Each `Under` adds one segment to the path, from the inside out: `product`, then `2`, then `lines`, which gives
`lines.2.product` on the wire. The domain never sees a field name. Only the use case knows where things sit on the
form (R2).

### What these show

- **The domain owns the rules.** Value-object factories (`PersonName.Create`, `Money.Of`) and aggregate factories
  (`Invoice.CreateSale`) return `Result<T>`. That is the only validation there is, so it can't drift from the domain.
- **The use case decides where each failure belongs.** `.Under(field)` puts it on a form field. `.AsGeneral()` makes
  it a page-level error.
- **Collecting composes.** `Collect` takes results and returns a result, so a collect can go inside another one,
  as deep as the form is.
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
- **A bare `Failure` passed to `Collect` throws.** `Collect` takes any union, so the compiler can't stop it; convert
  it first (`Result r = failure;`). An analyzer for this is on the list.
- **It uses C# 15 unions (`[Union]`)**, so it needs .NET 11.
