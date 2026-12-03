# How I used AI on this assignment

I used Claude, in Claude Code, as a pair programmer throughout. This note says how, so that what you read is clear about who decided what.

## How the work went

- **Plan first.** Before any code, each topic was broken into steps, and each step started from a short plan that I reviewed: for Topic 2, the domain, the application layer, the infrastructure, the API, and the README.
- **Small steps, each reviewed.** Every step ended with a code review of its own diff before it was committed, and the review's fixes went into the same commit. The history shows one commit per step.
- **The decisions are mine.** The AI proposed options and their trade-offs; I chose. For example:
  - the solution layout: a pure domain per bounded context, with the ports in the application layer;
  - one class per field type (`TextboxField`, `DropdownField`) instead of a switch on the type;
  - EF Core, one DbContext and schema per bounded context, and SQL Server 2022 as the minimum;
  - the tenant from a header, as a stand-in for a claim, with composite foreign keys that include it;
  - the database collation as a written assumption, rather than pinned on the columns;
  - two concurrent deactivations as a known limitation at first, then fixed with a `rowversion` on the field when a later review raised it again;
  - clearing a value as its own `DELETE`, so a `PUT` without a value is a 400.

## What I did myself

Claude wrote most of the first drafts of the code. My part was the design and the checking:

- I read and reviewed every diff before it was committed, and rejected changes I didn't want.
- I ran the requests against the running Api and tested the behavior by hand.
- I questioned the design as I went: why each class exists, why it sits where it does, and what the alternative would be. I kept only what I could defend.
- After each review I decided which findings to fix, which to write down as assumptions, and which to leave as next steps. I also brought in a second, independent review and judged its findings one by one.

## How the output was checked

Compiling was never the bar. Every rule has to be proven by a test, and the tests themselves were tested:

- **Unit tests** for both domains and all the handlers, and **integration tests** on a real SQL Server for the mappings, the constraints, tenant isolation and the conflicts (224 tests in total).
- **Mutation testing:** each rule was broken on purpose, one at a time, to confirm that a test fails. Where a mutation survived, a test was missing, and it was added.
- **Probes before fixes:** when a review suspected a bug, a temporary test or request first showed it happening, and only then was it fixed.
- **The running Api:** every endpoint and error code was tried with real HTTP requests (`src/Api/Api.http`, and curl).
- **Diagrams** in the README were rendered with two versions of Mermaid.

## What the reviews caught

The reviews found real problems, not only style. A few examples:

- A fixed-amount promotion in another currency failed every order of the tenant in that currency with a 422; now it is skipped, as a coupon is.
- Two admins deactivating the last two options of a dropdown at the same moment could leave it with no active option (write skew); a concurrency token on the field now turns the second request into a 409.
- An unknown JSON property was silently ignored, which could clear a value or price an order without its coupon; now it is a 400.
- Two labels that only the database collation treats as equal ("Straße" and "Strasse") gave a misleading 409; now they are a 422.

## Where I'd be careful

AI code tends to be plausible rather than correct in exactly the places these reviews looked: concurrency, data access, and the edges of business rules. That is why those parts have integration tests on a real database, and why every rule was broken on purpose before I trusted its test.
