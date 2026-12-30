# AspDeck

A web app for ASP.NET, composed of objects. [README.md](README.md) shows one.

## Rules

The general rules live in the maintainer's Home repo, which is private. Read the file for the task before the first
line.

| File | What it holds |
| --- | --- |
| `AGENTS.md` | the language we talk and write in, and the rules for a comment |
| `docs/naming.md` | every name |
| `docs/csharp-design.md` | objects, interfaces, null, composition, flow, layout and tests |
| `docs/tonga.md` | what Tonga already has, read ahead of a new class |
| `docs/writing.md` | every text, from a doc comment to a pull request |
| `docs/workflow.md` | how we work on a change, from the first question to the push |
| `docs/dotnet-sandbox.md` | building and testing .NET in the agent sandbox |

`docs/csharp-stack.md` is for an app. AspDeck itself references neither Apia nor Eluvion, by
[ADR 0003](docs/adr/0003-an-app-joins-aspdeck-apia-and-eluvion.md).

AspDeck brings `OneOf` along and works without a further library. Beside it, the README, the guide and every example outside [ADR 0003](docs/adr/0003-an-app-joins-aspdeck-apia-and-eluvion.md),
[ADR 0050](docs/adr/0050-a-package-answers-with-a-use-case.md), [docs/use-cases.md](docs/use-cases.md),
[docs/todo-app.md](docs/todo-app.md), the [README of AspDeck.Eluvion](src/AspDeck.Eluvion/README.md) and the projects
`examples/Todos*` use plain C# alone, without a call of Eluvion, Apia or Tonga.

### A new feature

A new feature serves a simple and a complex app with the same objects, by the three rules of
[ADR 0018](docs/adr/0018-an-app-grows-without-a-rewrite.md).

It gets one short step with a user story in `docs/tea-shop.md` at most. Everything else about it goes into the page of its
topic in `docs/`. The README stays the guide for a first app.

### The README of a package

NuGet shows `src/<package>/README.md`, for a developer and for a language model that has the package folder alone. It has no
story and no steps:

| Part, in this order | What it holds |
| --- | --- |
| opening | what the package is and needs, and the install command |
| one whole program | every `using`, so it compiles as it stands. `FirstProgramTests` holds it |
| parts | a table with one line of code each. The most used ones, for `docs/reference.md` has all |
| rules | short lines: namespaces, what stops the start, what the analyzer reports, where secrets go |
| links | whole addresses, for NuGet opens no relative ones |

A change to a public name, a rule or a namespace updates the package README in the same pull request.

### A rule of the analyzer

An id is `DECK`, four digits and the name of the class without `Rule`, as in Snippers: `DECK1002_DroppedTask` belongs to
`DroppedTaskRule`.

### Exceptions of this repo

[Snippers](https://github.com/Meerownymous/Snippers) holds the build of every project to the C# rules, and a review holds
the rest. `.editorconfig` names what passes:

| Where | What passes | Why |
| --- | --- | --- |
| an ingredient, a route, a feature and `WebApp` | a name without the noun of its interface: `Url`, `Routes`, `Get`, `NoLogging` | an app reads as the list of what it has: `new WebApp(new Url(…), new Routes(…))` |
| a value of a request and an answer to an outcome | a name without the noun of its interface: `JsonBody`, `Ok200` | a route reads as one sentence: `.Taking(new JsonBody<NewOrder>()).Responding(orders.Add, new Created201(), new Conflict409())` |
| a use case of Eluvion and its steps | a name without the noun of its interface: `Ordering`, `WishAsOrder` | Eluvion names a step for its result, so a chain reads as a sentence |
| `NullFallback` | `SNIP1016_NullLiteral` around one comparison, `SNIP1026_NullableSignature` on the value it takes | a third-party API answers null, and this class alone takes it |
| a class of Tonga's `IText` | a name without the noun: `UnusedUrl` | Tonga names its own texts `Trimmed` and `Joined` |

## Pull requests

The session that built a change opens its pull request with a title and a text, or writes them if it is open already.
The workflow `prose` turns a pull request red without them. `scripts/prose-check` is a copy of the one in the Home repo.

## Agent skills

### Issue tracker

Issues live as GitHub issues in `Meerownymous/AspDeck`, via the `gh` CLI. See `docs/agents/issue-tracker.md`.

### Triage labels

The five canonical roles, each label string equal to its name. See `docs/agents/triage-labels.md`.

### Domain docs

Single-context: `GLOSSARY.md` and `docs/adr/` at the repo root. See `docs/agents/domain.md`.

### Performance review

Every change to code ends with the skill `performance-review` of the Home repo, the change against `main`. It runs alone,
once the other reviews are done. A case that got worse is fixed, or the pull request says why it stays.
See `docs/agents/performance-review.md`.
