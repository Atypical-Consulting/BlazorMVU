---
id: 4
title: Extend the shared Renovate preset
status: accepted
date: 2026-12-06
deciders:
- Philippe Matray
tags:
- subject:github
---

# Extend the shared Renovate preset

## Context and Problem Statement

Axis 3: standalone Renovate configs drift from the house preset.

## Decision Outcome

`renovate.json` is two lines extending `local>OWNER/.github:renovate-base`, OWNER being the repository's own account; the `renovate-ci` tier if and only if a workflow triggers on `pull_request`.

```virgil
checks:
  - builtin: renovate-preset
```

## Consequences

- Compare a divergent standalone config before adopting the preset (Filament kept `helpers:pinGitHubActionDigests`, which the preset lacked).
- Never judge an archived repository's Renovate backlog.
- `OWNER/.github` stays: it hosts the preset.
