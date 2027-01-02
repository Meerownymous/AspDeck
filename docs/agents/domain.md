# Domain Docs

This page tells the engineering skills how to use the domain documentation of this repo when they explore the code.

## Before exploring, read these

- **`GLOSSARY.md`** at the repo root.
- **`docs/adr/`**: read the ADRs about the area you're going to work in.

If any of these files don't exist, **proceed silently**. Don't mention that they are missing, and don't suggest creating them upfront. The `/domain-modeling` skill (reached via `/grill-with-docs` and `/improve-codebase-architecture`) creates them later, when a term or a decision is actually settled.

## File structure

AspDeck is a repo with a single context:

```
/
├── GLOSSARY.md
├── docs/adr/
│   ├── 0001-an-ingredient-names-its-place.md
│   └── 0002-an-app-put-together-wrong-does-not-start.md
├── src/
└── tests/
```

## Use the glossary's vocabulary

When you name a domain concept, use the term as `GLOSSARY.md` defines it. This applies to everything you write, such as an issue title, a refactor proposal, a hypothesis or a test name. Don't use synonyms that the glossary explicitly avoids. The Home repo's `docs/writing.md` says that every text uses these words and explains every other one.

If the concept you need isn't in the glossary yet, there are two possible reasons. Maybe you're inventing a word that the project doesn't use, so reconsider it. Or the glossary really has a gap, so note it for `/domain-modeling`.

## Flag ADR conflicts

If your output contradicts an existing ADR, say so in your output:

> _Contradicts ADR-0004 (a route is closed until it is opened), but worth reopening because…_

If a design departs from an accepted ADR, rewrite the ADR so that it says what holds today. Keep its measurements and its reasons about security. An ADR has no note about its old form, because git has it.

Only write a new ADR if all three are true:

- we had good reasons for the option that we rejected
- no rule covers the decision
- without the ADR, somebody would undo the decision, because the code doesn't show its reason
