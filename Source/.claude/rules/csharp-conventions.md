---
paths:
  - "**/*.cs"
---

# C# conventions

Based on the .NET docs C# coding conventions. If the project has an
`.editorconfig`, it takes precedence over these rules.

- Four-space indentation, no tabs. File-scoped namespaces. `using`
  directives outside the namespace.
- Use the newest C# features: collection expressions for every collection,
  raw string literals over escapes or verbatim strings, `required` properties
  to force initialization on DTOs (Domain entities use constructors, see
  below), target-typed `new()`.
- Primary constructor parameters: PascalCase on records, camelCase on
  classes and structs.
- Use expression-based (`$"{x}"`) string interpolation for short strings and
  `StringBuilder` for appending in loops.
- Only catch exceptions you can handle. Never catch `System.Exception`
  without an exception filter. Prefer specific exception types.
- Use `using` declarations (no braces) instead of try/finally-only-Dispose.
- Use `Func<>`/`Action<>` instead of custom delegate types.
- Qualify static members with the class that declares them, never a derived
  class.
- LINQ: meaningful query variable names, PascalCase aliases in anonymous
  types, `where` before other clauses, multiple `from` over `join` for
  inner collections.
- Allman braces. One statement and one declaration per line. Break long
  statements before binary operators. Use parentheses to make clauses clear.
- Comments: `//` on their own line, starting with a capital letter and ending
  with a period. XML doc comments on public members. No `/* */` blocks.

## Project rules

- Prefer records for immutable DTOs.
- Keep controllers thin. Business logic belongs in services.
- Domain project entities: only a constructor is allowed to set property
  values. No public setters — use `init` (or private `set`) plus a constructor
  that takes the required fields, so an entity can never exist in an invalid
  state.
- Tests: use Shouldly for assertions, not MSTest's Assert.
