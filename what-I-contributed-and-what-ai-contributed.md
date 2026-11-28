# What I contributed, and what AI contributed

The Stock Keeper is a practice project for DDD and clean architecture. I used an AI assistant (Claude) in three ways:

- **a challenger** for my design ideas: it raised edge cases and pushed back, and I decided;
- **a reviewer** of my code;
- **an implementer**, at my explicit request, for parts I chose to hand off.

Every design decision recorded in the repo is mine unless it's listed below as AI's.

## What I designed and wrote

**Design**
- The domain model, from my own EventStorming (`specs/events.md`): people, products and invoices, and their rules.
- **Invoices:**
  - drafts live only in the frontend; an issued invoice never changes;
  - sales and purchases are separate kinds;
  - counterparty and product snapshots are kept on the invoice;
  - the stored totals, discounts and tax rules;
  - corrections are amendments, a separate aggregate, with numbering and cancellation;
  - the stance: tamper-evident, not tamper-proof.
- **Concurrency:**
  - double submits are caught by a shared counter under a pessimistic lock;
  - stale drafts are caught by per-product versions, checked atomically at save;
  - the lock order.
- **Business rules:** overselling is legal, the restock date is the day the purchase is entered, one fixed role per
  person, and products are archived rather than deleted.
- **API contract:**
  - the error format: codes, not messages;
  - field paths number lines from 1;
  - separate sale and purchase endpoints;
  - times are Cairo local time on the wire and UTC in storage.
- **Conventions:**
  - how domain objects are reconstituted from the database;
  - the projection pattern, with banned APIs;
  - optional values in results;
  - queries kept separate from repositories;
  - my dependency policy (licences and governance).
- **The results framework** (built during an earlier learning project): its rules, for example that failures are
  placed by the use case and that misuse throws whether or not validation fails. The AI challenged them and wrote
  parts of the implementation.

**Code**
- The people and products slices end to end, domain to API, with the AI reviewing.
- The domain value objects and the `Person` and `Product` aggregates.
- The start of `IssueSaleHandler`, including the design of the one-pass line loop (one failure fold per kind).

## What the AI designed and wrote

**Code written at my request, implementing my decisions**
- **The first version of the invoices slice**, written from my design while I was away:
  - the document-counter table and its port;
  - transactions on the unit of work;
  - the invoice repository and its mapping;
  - product versions on the aggregate;
  - stock moves (`RecordSale`/`RecordPurchase`);
  - the issue handler;
  - the list, last-issued and issue endpoints.

  I reviewed it the next day and gave seven decisions.
- **Those decisions, applied:**
  - version checks handed to the database's UPDATE;
  - input guards on stock moves;
  - the request split into sale and purchase;
  - unknown JSON fields refused;
  - the local-time attribute and the UTC/local conversions;
  - 1-based collection paths in error responses;
  - error-code renames;
  - empty invoices refused.
- **Splitting invoices by kind** (my call): the sale and purchase factories on `Invoice` and `InvoiceLine`, and the
  two handler skeletons.
- **Finishing `IssueSaleHandler`** from my unfinished version:
  - the issue-date conversion;
  - the transaction;
  - the counters;
  - the stale-draft check;
  - the stock moves;
  - save and commit.
- **`IssuePurchaseHandler`, all of it**, as a deliberate near-copy of the sale handler (my call: no shared base).
- **Plumbing:** the API error pipeline, copied from the learning project; migrations; smoke-test and data-seeding
  scripts.

**Design work by the AI**
- The numbered rule lists at the top of the handlers (S1–S16, P1–P17), written from my decisions. I reworded some.
- Mechanisms it proposed and I accepted:
  - handing the draft's version to EF (`ExpectVersion`) instead of comparing versions before the save;
  - each failure kind kept in its own collection inside the line loop;
  - a rollback giving the counter's number back.
- Pushback I acted on, for example:
  - the race between the version check and the save;
  - false staleness from irrelevant edits, which I accepted;
  - a backdated purchase moving `LastRestock` backwards;
  - archiving products instead of deleting them, which keeps the invoice links valid.
- Bugs it found in its own code and fixed, for example a failure passed to `Collect` without converting it to a
  `Result`.

**Writing**
- `Domain/Common/Results/usage.md` and this file.

## In one sentence

I designed the system and wrote most of its foundations. The AI challenged the design, reviewed my code, and wrote
the invoice use cases and the plumbing from my decisions, which I then reviewed.
