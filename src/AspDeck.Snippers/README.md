# AspDeck.Snippers

The rules for the style of an app with [AspDeck](https://www.nuget.org/packages/AspDeck) and its routes. If you break
a rule, the build shows you the line.

There are two packages with the same rules. Install one of them:

| Package | A broken rule |
| --- | --- |
| `AspDeck.Snippers.Harsh` | fails the build |
| `AspDeck.Snippers.Tolerant` | is a warning |

```bash
dotnet add package AspDeck.Snippers.Harsh
```

## The rules

| Id | Rule |
| --- | --- |
| [DECK2001_RoutePathLine](https://github.com/Meerownymous/AspDeck/blob/main/docs/rules/DECK2001_RoutePathLine.md) | A path stands on the line of its route |
| [DECK2002_ScatteredRoutes](https://github.com/Meerownymous/AspDeck/blob/main/docs/rules/DECK2002_ScatteredRoutes.md) | Routes with the same first part are in one group |
| [DECK2003_ExposedStep](https://github.com/Meerownymous/AspDeck/blob/main/docs/rules/DECK2003_ExposedStep.md) | An app shows use cases, and none of their steps |
| [DECK2004_BusyLambda](https://github.com/Meerownymous/AspDeck/blob/main/docs/rules/DECK2004_BusyLambda.md) | A lambda of an app only fills a wish |

```csharp
// Breaks the rule
new Get(
    "/teas/{id}",
    (Guid id) => teas.Find(id)
)

// Follows it
new Get("/teas/{id}",
    (Guid id) => teas.Find(id)
)
```

The package `AspDeck` itself brings three more rules, `DECK1001_UnfillableRecord` to `DECK1003_UnansweredRefusal`. They
find mistakes that keep an app from working. The general C# rules are in
[Snippers](https://github.com/Meerownymous/Snippers), which has two packages as well.

## Change the severity of a rule

Your `.editorconfig` can set each rule to another severity, for the whole project or for a folder:

```ini
[*.cs]
dotnet_diagnostic.DECK2001_RoutePathLine.severity = none
```

## What stops the build

| Id | When |
| --- | --- |
| `DECK901_PackageChoice` | the project has both packages |
| `DECK902_SkippedRules` | the project uses Harsh, and `RunAnalyzers` or `RunAnalyzersDuringBuild` switches the rules off |
