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

### Exceptions of this repo

| Where | What passes | Why |
| --- | --- | --- |
| an ingredient, a route and `WebApp` | a name without the noun of its interface: `Url`, `Routes`, `Get` | an app reads as the list of what it has: `new WebApp(new Url(…), new Routes(…))` |
| `IPipe`, `IOptional`, `OptFull` and `OptEmpty`, with their members | the names Tonga gives them | a word means the same here as in the library beside it |
| `IConfigure`, with its member | a verb as the name of an interface | nothing uses it, and [#12](https://github.com/Meerownymous/AspDeck/issues/12) takes it out |
| code from 0.6.0 whose shape no change has touched | the older form, with nullable reference types off in `src/AspDeck` | it is older than the rules, and a change brings what it touches up to them |

No analyzer holds the build to the rules, so a review does.

## Agent skills

### Issue tracker

Issues live as GitHub issues in `Meerownymous/AspDeck`, via the `gh` CLI. See `docs/agents/issue-tracker.md`.

### Triage labels

The five canonical roles, each label string equal to its name. See `docs/agents/triage-labels.md`.

### Domain docs

Single-context: `GLOSSARY.md` and `docs/adr/` at the repo root. See `docs/agents/domain.md`.
