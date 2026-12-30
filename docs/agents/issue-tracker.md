# Issue tracker: GitHub

Issues and specs for this repo live as GitHub issues in `Meerownymous/AspDeck`. Use the `gh` CLI for all operations.

## Conventions

- **Create an issue**: `gh issue create --title "..." --body "..."`. Use a heredoc for multi-line bodies. The title is an order and begins with its verb, as the section "Issue" of the Home repo's `docs/writing.md` says.
- **Read an issue**: `gh issue view <number> --json number,title,body,labels,comments`.
- **List issues**: `gh issue list --state open --json number,title,body,labels,comments --jq '[.[] | {number, title, body, labels: [.labels[].name], comments: [.comments[].body]}]'` with the `--label` and `--state` filters you need.
- **Make an issue a sub-issue of a parent**: `gh issue create --parent <parent> ...`, or `gh issue edit <parent> --add-sub-issue <child>` afterwards (`gh` 2.94+). Older `gh`: `gh api --method POST repos/Meerownymous/AspDeck/issues/<parent>/sub_issues -F sub_issue_id=<child-db-id>` (database id, as in **Blocking** below). If sub-issues aren't available, put `Part of #<parent>` below the goal of the child.
- **Blocking**: use GitHub's **native issue dependencies**. They are the canonical form, and you can see them in the UI. Add one with `gh issue create --blocked-by <n>,<n> ...` or `gh issue edit <child> --add-blocked-by <blocker>` (`gh` 2.94+). Older `gh`: `gh api --method POST repos/Meerownymous/AspDeck/issues/<child>/dependencies/blocked_by -F issue_id=<blocker-db-id>`. The `<blocker-db-id>` is the blocker's numeric **database id**: `gh api repos/Meerownymous/AspDeck/issues/<n> --jq .id`. The `#number` and the `node_id` don't work there. If dependencies are off, put a `Blocked by: #<n>, #<n>` line below the goal of the child. A ticket is unblocked when every blocker is closed.
- **Count open blockers**: `gh api repos/Meerownymous/AspDeck/issues/<n> --jq .issue_dependencies_summary.blocked_by` only counts open blockers. If it returns 0, you can start. `gh issue view <n> --json blockedBy` also lists closed blockers, so filter it: `--jq '[.blockedBy.nodes[] | select(.state == "OPEN")] | length'`.
- **Comment on an issue**: `gh issue comment <number> --body "..."`
- **Apply / remove labels**: `gh issue edit <number> --add-label "..."` / `--remove-label "..."`
- **Close**: post the explanation with `gh issue comment <number> --body "..."`, then `gh issue close <number>`. If the issue is already closed, `gh issue close --comment` drops the comment and still exits 0.

## Form of a text

The body of an issue starts with `## Goal`, followed by `## Why`, `## Today` and `## Done when`. A pull request has
`## Goal`, `## What`, `## Why` and `## Verified`. The Home repo's `docs/writing.md` explains the form and the word limit of
both. Before you send one with `gh`, run the Home repo's `scripts/prose-check issue <file>` or
`scripts/prose-check pr <file>` on the body. Run `scripts/prose-check title "<title>"` on the title.

## The target repo

Only create issues in `Meerownymous/AspDeck`. In a fork, `gh` may pick the upstream parent by default. So before the first
`gh issue create` of a session, check the target with `gh repo view --json nameWithOwner`. If it is not the user's repo,
ask them to confirm it. If a repo was renamed, older clones still have its old URL. So if `gh repo view` and
`git remote -v` differ, trust `gh repo view`.

## Pull requests as a triage surface

**PRs as a request surface: no.** _(Set to `yes` if this repo treats external PRs as feature requests; `/triage` reads this flag.)_

If it is set to `yes`, PRs get the same labels and states as issues. Use the matching `gh pr` commands:

- **Read a PR**: `gh pr view <number>`, then `gh pr view <number> --comments`, and `gh pr diff <number>` for the diff. Without a TTY, `--comments` only prints the comments and leaves out the body.
- **List external PRs for triage**: `gh api --paginate 'repos/{owner}/{repo}/pulls?state=open' --jq '.[] | select(.author_association | IN("OWNER","MEMBER","COLLABORATOR") | not) | {number, title, author: .user.login, author_association, labels: [.labels[].name]}'`.
- **Comment / label / close**: `gh pr comment`, `gh pr edit --add-label`/`--remove-label`, `gh pr close`.

On GitHub, issues and PRs share the same numbers, so `#42` can be either one. Try `gh pr view 42` first, then `gh issue view 42`.

## When a skill says "publish to the issue tracker"

Create a GitHub issue. Its body always has the form from the Home repo's `docs/writing.md`, even if the skill has its own
template. That form is `## Goal`, `## Why`, `## Today` and `## Done when`, in at most 150 words. Run
`scripts/prose-check issue` on the body before you send it with `gh`.

## When a skill says "fetch the relevant ticket"

Read it as described in **Read an issue** above.

## Wayfinding operations

`/wayfinder` uses these. The **map** is a single issue, and its **child** issues are the tickets.

- **Map**: a single issue labelled `wayfinder:map`, with the Notes / Decisions-so-far / Fog body. Create it with `gh issue create --label wayfinder:map`.
- **Child ticket**: an issue linked to the map as a GitHub sub-issue (see **Make an issue a sub-issue of a parent**). If sub-issues are off, add the child to a task list in the map body and put `Part of #<map>` below the goal of the child. Its label is `wayfinder:<type>` (`research`/`prototype`/`grilling`/`task`). When a developer claims the ticket, it is assigned to them.
- **Blocking**: see **Blocking** under Conventions.
- **Frontier query**: list the map's open sub-issues with no assignee and no open blocker, in map order. Take the first one. `gh api --paginate repos/{owner}/{repo}/issues/<map>/sub_issues --jq '.[] | select(.state == "open" and (.assignees | length) == 0 and .issue_dependencies_summary.blocked_by == 0) | "#\(.number) \(.title)"'`. If sub-issues are off, read the children from the map's task list. Skip any that has an assignee or an open issue in its `Blocked by` line.
- **Claim**: run `gh issue edit <n> --add-assignee @me` before the session writes anything else.
- **Resolve**: `gh issue comment <n> --body "<answer>"`, then `gh issue close <n>`, then add a short summary with a link to the map's Decisions-so-far.
