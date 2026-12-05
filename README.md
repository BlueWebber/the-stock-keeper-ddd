# The Stock Keeper

[![CI](https://github.com/BlueWebber/the-stock-keeper-ddd/actions/workflows/ci.yml/badge.svg)](https://github.com/BlueWebber/the-stock-keeper-ddd/actions/workflows/ci.yml)

A backend for a small shop's records: its customers and suppliers, its products and stock, and the sale and purchase
invoices that move that stock. Built with Domain-Driven Design and Clean Architecture on .NET 11 and PostgreSQL.

It's a record keeper, not a till: it doesn't take payments. Its job is to make the shop's records trustworthy enough to
hand to an accountant, so the design closes the doors that would let a record misrepresent what happened (unlinked,
unexplained, deleted, or with gaps in its numbering).

The React client lives in its own repository, [the-stock-keeper-frontend](https://github.com/BlueWebber/the-stock-keeper-frontend).

![The layers, and who depends on whom](specs/stock-keeper-structure.png)

## What it does

| Area | Status |
|---|---|
| **People**: customers and suppliers, with contact details, a note, and paging | done |
| **Products**: catalogue, sell prices, stock on hand, last restock date | done |
| **Sale and purchase invoices**: issued in one transaction, numbered without gaps, stock moved | done |
| **Amendments**: credit and debit notes against an issued invoice, with a required reason | in progress |
| Name search, invoice details, stock adjustments, PDF printing | planned |

## Design decisions worth a look

**Layers and the dependency rule.** Domain → Application → Infrastructure and Api, with the dependencies pointing
inward. The Domain references no framework. The Application defines the ports it needs (repositories, query ports,
the clock), and Infrastructure implements them with EF Core.

**Errors as values, placed where the client can use them.** Use cases return results, not exceptions:
`Success | Failure`, where a failure is `Rejected | NotFound | Conflict | Unavailable`, built on C# 15 unions. Each
issue is placed at the request path it's about (`lines.2.product`), so the API answers in one shape the client can map
onto its form fields. An exception means a bug and becomes a logged 500. The rules the framework enforces are numbered
and cross-referenced in the code. See [usage.md](src/TheStockKeeper.Domain/Common/Results/usage.md) for the problem it
solves, an example handler and real responses.

**Invoices are immutable from birth.** Drafts live in the client. The server has one "issue" command per kind, which
runs in a single transaction:

- **Numbering without gaps.** Sale numbers come from a counter row, taken with a pessimistic lock
  (`UPDATE … RETURNING`), with locks always taken in the same order. A unique index backs it up. A gap in the
  sequence would suggest a deleted invoice, so there can't be one.
- **Double submits are refused.** The client sends back the last invoice number it saw. If the server's counter has
  moved on, the request is answered with a 409.
- **Stale drafts are caught.** Each draft line carries the version of its product (PostgreSQL's `xmin`), checked
  atomically when the invoice is saved. A product changed since the draft was opened means a 409, and the client
  offers to refresh while keeping the lines.
- **Snapshots.** An invoice keeps the counterparty's name and contact details and each product's name as they were
  when it was issued, so a reprint is always identical.

**Time.** The shop is in Cairo. The client sends wall-clock times without an offset, and the server converts them to
UTC with the Cairo time zone rules. An hour skipped by a daylight-saving change is refused, not guessed. Dates stay
local, instants are stored in UTC, and comparisons run in UTC.

**Reads and writes are separate (CQRS-lite).** Writes load aggregates through repositories. Reads go through query
ports that project straight to read models with one compiled projection per type. A banned-API analyzer makes the
projection rule a build error in Infrastructure.

**Trusting the database on the way out.** Value objects validate input once, on the way in. Loading from the database
goes through a separate reconstitution path (`FromStorage`), so tightening a rule never makes existing rows
unreadable.

The domain events, written before the code (EventStorming), are in [specs/events.md](specs/events.md).

## Tech

.NET 11 (C# 15) · ASP.NET Core controllers · EF Core 11 with Npgsql · PostgreSQL · xUnit with
`WebApplicationFactory` · CSharpier · Microsoft.CodeAnalysis.BannedApiAnalyzers

## Running it

You need the .NET 11 SDK and a PostgreSQL server.

1. Create `src/TheStockKeeper.Api/.env` (git-ignored) with your connection string:
   ```
   ConnectionStrings__StockKeeperContext=Host=localhost;Database=stock_keeper;Username=…;Password=…
   ```
2. Restore the tools and create the database:
   ```
   dotnet tool restore
   dotnet ef database update --project src/TheStockKeeper.Infrastructure --startup-project src/TheStockKeeper.Api
   ```
3. Run the API on the port the client expects:
   ```
   dotnet run --project src/TheStockKeeper.Api --urls http://localhost:5199
   ```

## Tests

```
dotnet test
```

- **`TheStockKeeper.Domain.Tests`**: the domain's rules with no database: value objects, products and stock
  movements, invoice lines and their arithmetic (discounts, per-line tax rounding), invoices (numbers, counterparty
  roles, clock skew, duplicate products), and the results framework, rule by rule (R1–R20).
- **`TheStockKeeper.Api.Tests`**: end to end over HTTP against a real PostgreSQL database. Each test class gets a
  throwaway database, migrated with the app's own migrations and dropped afterwards. They cover the wire shape of every
  kind of error (the framework's own 400s and 413 included), numbering, double submits, stale drafts (and that a
  refused invoice rolls back its number and stock), Cairo time zone handling including the skipped daylight-saving
  hour, and unknown fields refused.
- **Concurrency**: the same draft sent 20 times at once is issued exactly once, refused as a double submit; 20 clerks
  selling the same product at once, each refreshing on a 409 as the client does, get consecutive numbers with no gaps
  or duplicates, and the stock adds up.

The end-to-end tests use the same connection string as the app (step 1 above, or the environment variable). Only the
database name is replaced, and the role needs the `CREATEDB` privilege. CI runs everything on every push, against a
PostgreSQL service container ([ci.yml](.github/workflows/ci.yml)), after checking the formatting.

## Layout

```
src/
  TheStockKeeper.Domain/          People, Products, Invoices, Amendments; Common/Results (the error framework)
  TheStockKeeper.Application/     One folder per feature: commands, queries, handlers, the ports they need
  TheStockKeeper.Infrastructure/  EF Core: configurations, converters, repositories, query ports, counters
  TheStockKeeper.Api/             Controllers, request/response contracts, the error pipeline (one wire shape)
tests/
  TheStockKeeper.Domain.Tests/    Unit tests of the domain and the results framework
  TheStockKeeper.Api.Tests/       End-to-end tests over HTTP on a throwaway PostgreSQL database
specs/                            Domain events and the structure diagram
```
