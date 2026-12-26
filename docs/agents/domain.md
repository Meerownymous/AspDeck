# Domain Docs

How the engineering skills should consume this repo's domain documentation when exploring the codebase.

## Before exploring, read these

- **`GLOSSARY.md`** at the repo root.
- **`docs/adr/`**: read ADRs that touch the area you're about to work in.

If any of these files don't exist, **proceed silently**. Don't flag their absence; don't suggest creating them upfront. The `/domain-modeling` skill (reached via `/grill-with-docs` and `/improve-codebase-architecture`) creates them lazily when terms or decisions actually get resolved.

## File structure

AspDeck is a single-context repo:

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

Your output names domain concepts in an issue title, a refactor proposal, a hypothesis or a test name. Use each term as defined in `GLOSSARY.md`. Don't drift to synonyms the glossary explicitly avoids. The Home repo's `docs/writing.md` asks every text to use these words and to explain every other one.

If the concept you need isn't in the glossary yet, that's a signal: either you're inventing language the project doesn't use (reconsider) or there's a real gap (note it for `/domain-modeling`).

## Flag ADR conflicts

If your output contradicts an existing ADR, say so in your output:

> _Contradicts ADR-0004 (a route is closed until it is opened), but worth reopening because…_

A design that departs from an accepted ADR gets its own ADR and an amended line in the old one (the Home repo's `docs/workflow.md`, Verifying).
