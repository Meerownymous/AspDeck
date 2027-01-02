# AspDeck

AspDeck is a library for ASP.NET. You write a web app with it as a list of objects. [README.md](README.md) shows one.

## Rules

The general rules live in the maintainer's Home repo, which is private. Read the file for the task before the first
line.

| File | What you find there |
| --- | --- |
| `AGENTS.md` | the language we talk and write in, and the rules for a comment |
| `docs/naming.md` | every name |
| `docs/csharp-design.md` | objects, interfaces, null, composition, flow, layout and tests |
| `docs/tonga.md` | what Tonga already has. Read it before you write a new class |
| `docs/writing.md` | every text, from a doc comment to a pull request |
| `docs/workflow.md` | how we work on a change, from the first question to the push |
| `docs/dotnet-sandbox.md` | building and testing .NET in the agent sandbox |

`docs/csharp-stack.md` is only for apps.

### Packages

| What we add | Where it goes |
| --- | --- |
| an ingredient that needs nothing but .NET, `OneOf` and `Replycate` | `AspDeck` |
| an ingredient that needs another foreign package | a package of its own, such as `AspDeck.Azure`, so only the apps that use it get the foreign package |
| what connects AspDeck with Eluvion or another library | a package of its own, such as `AspDeck.Eluvion`. `AspDeck` itself references neither Apia nor Eluvion |
| something that has to be stored | an interface in `AspDeck`, which the app implements |

AspDeck comes with `OneOf` and `Replycate` and needs no other library. Apart from that, the README, the guide and every example only use
plain C#. They never call Eluvion, Apia or Tonga. Only these places may:

- [ADR 0057](docs/adr/0057-a-common-outcome-has-a-usual-answer.md)
- [docs/use-cases.md](docs/use-cases.md), [docs/todo-app.md](docs/todo-app.md), and the database check in
  [docs/production.md](docs/production.md#check-the-database)
- the [README of AspDeck.Eluvion](src/AspDeck.Eluvion/README.md)
- the projects `examples/Todos*`

### What every ingredient keeps to

| Rule | Example |
| --- | --- |
| a sure mistake in the composition [keeps the app from starting](docs/adr/0002-an-app-put-together-wrong-does-not-start.md), and the message names the ingredients. A likely mistake is a `StartWarning` | an app with two `OnError` doesn't start, and `Https` without a port warns |
| [protection is on from the start](docs/adr/0009-an-app-has-protection-built-in.md), and the code shows each opening | `Open`, `AllowedRequests` |
| an error names a setting and never its value, because it may be a secret. A `RedactedLog` [only shows the fields that the app names](docs/adr/0040-a-log-names-what-it-shows.md) | `The number settings.Value("Orders:Limit", 5) is outside of 1 to 100.` |

### A new feature

A new feature must work for a simple app and for a complex one, with the same objects:

| Who uses it | What must be true |
| --- | --- |
| a simple app | the feature takes one more line at most |
| a complex app | it puts the same objects together, and nobody has to rewrite a route |
| an app without the feature | it doesn't notice the feature, except for [protection that every app needs](docs/adr/0009-an-app-has-protection-built-in.md) |

It gets at most one short step with a user story in `docs/tea-shop.md`. Everything else about it goes into the page in
`docs/` that covers its topic. The README stays the guide for a first app.

### The README of a package

NuGet shows `src/<package>/README.md`. Its readers are developers, and language models that only see the package folder. It
has no story and no steps:

| Part, in this order | What goes in |
| --- | --- |
| opening | what the package is and needs, and the install command |
| one whole program | the complete code with every `using`, so it compiles without changes. `FirstProgramTests` checks it |
| parts | a table with one line of code for each part. Only list the most used ones, because `docs/reference.md` has them all |
| rules | short lines: namespaces, what keeps the app from starting, what the analyzer reports, where secrets go |
| links | full URLs, because relative links don't work on NuGet |

If you change a public name, a rule or a namespace, update the package README in the same pull request.

### The template for agents

The package `AspDeck.Templates` writes `templates/aspdeck-agents/AGENTS.md` into a project. The file tells an agent what it
needs to write an app, in about one page. If a change affects what it shows, update it in the same pull request.

| Check | What it does |
| --- | --- |
| `AdviceTests` | compiles each C# block and runs the rules of `AspDeck.Snippers` on it |
| `scripts/template-check` | starts a project from the template and builds it |

NuGet shows `templates/README.md` for this package.

### A rule of the analyzer

The id of a rule is `DECK`, four digits and the name of its class without `Rule`. Snippers does the same. For example,
`DECK1002_DroppedTask` is the id of `DroppedTaskRule`.

| Ids | Project | What goes in |
| --- | --- | --- |
| `DECK1…` | `src/AspDeck.Rules`, part of the package `AspDeck` | a mistake that keeps an app from working |
| `DECK2…` | `src/AspDeck.Snippers`, packed as `AspDeck.Snippers.Harsh` and `AspDeck.Snippers.Tolerant` | the style of an app and its routes |

A rule of `AspDeck.Snippers` has a page in `docs/rules` and a file in `tests/AspDeck.Canary` that breaks it once.
`scripts/package-check` proves with both that the rule runs in each package. The build checks AspDeck itself with these
rules.

### Exceptions of this repo

[Snippers](https://github.com/Meerownymous/Snippers) checks the C# rules in the build of every project, and a review
checks the rest. `.editorconfig` lists the exceptions for names, and
`snippers.exceptions` lists all others:

| Where | What is allowed | Why |
| --- | --- | --- |
| an ingredient, a route, a feature and `WebApp` | a name without the noun of its interface: `Url`, `Routes`, `Get`, `NoLogging` | an app reads like a list of what it has: `new WebApp(new Url(…), new Routes(…))` |
| a value of a request, and an answer to an outcome | a name without the noun of its interface: `JsonBody`, `Ok200` | a route reads like one sentence: `.Taking(new JsonBody<NewOrder>()).Responding(orders.Add, new Created201(), new Conflict409())` |
| a use case of Eluvion and its steps | a name without the noun of its interface: `Ordering`, `WishAsOrder` | Eluvion names a step after its result, so a chain reads like a sentence |
| a class of `IScalar`, ours or Tonga's | a name without the noun: `RangedNumber`, `UnrefusedOutcome` | it is named after the value it returns |
| `NullFallback` | `SNIP1016_NullLiteral` around one comparison, `SNIP1026_NullableSignature` on the value it takes | a third-party API returns null, and only this class deals with it |
| a class of Tonga's `IText` | a name without the noun: `UnusedUrl` | Tonga names its own texts the same way, such as `Trimmed` and `Joined` |

## Pull requests

The session that built a change also opens its pull request, with a title and a text. If the pull request is already open,
the session writes them there. Without them, the workflow `prose` fails. `scripts/prose-check` is a copy of the
one in the Home repo.

## Publish

The maintainer tags a commit of `main` with the version, such as `0.7.0`, and pushes the tag. This starts the job `publish`
of `ci-cd.yml`, which pushes every package to NuGet.

The job needs no stored key, because nuget.org trusts it through a policy under Trusted Publishing:

| Setting | Value |
| --- | --- |
| Repository owner | `Meerownymous` |
| Repository | `AspDeck` |
| Workflow file | `ci-cd.yml` |
| Secret `NUGET_USER` of the repository | the profile name of the nuget.org account that owns the policy |

## Agent skills

### Issue tracker

Issues live as GitHub issues in `Meerownymous/AspDeck`, via the `gh` CLI. See `docs/agents/issue-tracker.md`.

### Triage labels

We use the five canonical roles, and each label is spelled exactly like its role. See `docs/agents/triage-labels.md`.

### Domain docs

The repo has a single context, with `GLOSSARY.md` and `docs/adr/` at the repo root. See `docs/agents/domain.md`.

### Performance review

At the end of every change to code, run the skill `performance-review` of the Home repo. It compares the change with
`main`. Run it after the other reviews are done, with nothing else running. If a case got worse, fix it, or say in the
pull request why it stays.
See `docs/agents/performance-review.md`.
