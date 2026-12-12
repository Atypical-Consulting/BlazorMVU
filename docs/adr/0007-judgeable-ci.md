---
id: 7
title: Judgeable CI
status: accepted
date: 2026-12-06
deciders:
- Philippe Matray
tags:
- subject:ci
---

# Judgeable CI

## Context and Problem Statement

Axis 2: a workflow filtered on `pull_request: branches: [main]` in a `dev` repository never runs; its checks come out `skipped`, which is not green.

## Decision Outcome

At least one workflow fires on pull requests to the repository's default branch and builds. An analyzer is not a build.

```virgil
checks:
  - builtin: ci-judgeable
```

## Consequences

- Fix by removing the branch filter from `pull_request`; never touch `push`, since re-pointing it turns a silent repository red without repairing anything.
- Fixing the trigger reveals broken builds and does not repair them.
- For Renovate pull requests waiting on a verdict, fixing the trigger is the merge.
