---
id: 5
title: Use the house .editorconfig
status: accepted
date: 2026-12-06
deciders:
- Philippe Matray
tags:
- subject:dotnet
---

# Use the house .editorconfig

## Context and Problem Statement

Axis 4: LF, UTF-8, 4 spaces, file-scoped namespaces, Allman braces, sorted usings, `_camelCase`.

## Decision Outcome

Every repository carries the house `.editorconfig` (`editorconfig-dotnet` or `editorconfig-base`) at its root, with severities capped at `warning`.

```virgil
checks:
  - builtin: editorconfig
```

## Consequences

- The cap is deliberate: an `error` set by a sweep breaks builds nobody measured.
