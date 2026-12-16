---
name: commit
description: Stage files and propose a commit message. Use when the user asks to stage changes, prepare a commit, or propose a commit message. Never runs git commit — staging and message proposal only.
allowed-tools: Bash(git:*)
---

Stage the relevant files and propose a commit message. Do not run `git commit` under any circumstances — stop after proposing the message and wait for the user to confirm.

## Steps

1. Run `git status` to see all changes.
2. Run `git diff` (staged and unstaged) to understand what changed.
3. Stage the files that belong to this logical change using `git add <specific files>`. Never use `git add -A` or `git add .`. If the changes span unrelated concerns, stage only the cohesive subset and tell the user what was left out and why.
4. Propose a commit message following the rules below.
5. Stop. Do not run `git commit`.

## Commit message rules

- Start with a third-person singular present-tense verb: **adds**, **introduces**, **moves**, **removes**, **fixes**, **updates**, **proposes**, **completes**, **gives**, **renames**, etc.
- All lowercase.
- No colon separators.
- No conventional-commit prefixes (`feat:`, `fix:`, `chore:`, etc.).
- One short line — aim for under 70 characters.
- Describe what the commit does, not why (the PR or issue carries the why).

## Examples

```
introduces server-side pagination for vocabulary words list
adds Example entity and EF Core migration
moves Oxford parsers from UseCases to Infrastructure
removes UseCases reference from BlazorApp
proposes ai word enrichment change
```
