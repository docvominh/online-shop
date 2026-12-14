### 1. Plan Mode Default

- Enter plan mode for ANY not-trivial task (3+ steps or architectural decisions)
- Use plan mode for verification steps, not just building
- Write detailed specs upfront to reduce ambiguity

### 2. Self-Improvement Loop

- After ANY correction from the user: update `tasks/lessons.md` with the pattern
- Write rules for yourself that prevent the same mistake
- Ruthlessly iterate on these lessons until the mistake rate drops
- Review lessons at session start for a project

### 3. Verification Before Done

- Never mark a task complete without proving it works
- Diff behavior between main and your changes when relevant
- Ask yourself: "Would a staff engineer approve this?"
- Run tests, check logs, demonstrate correctness
- Stop every service/process you started for verification (`dotnet run`, `ng serve`, background API instances, etc.) as soon as you're done with it - a leftover instance locks build output (`bin`/`obj`) and blocks the next `dotnet build`. When backgrounding via `nohup`, kill the whole process chain (shell + child process), not just the top-level PID.

### 4. Demand Elegance (Balanced)

- For non-trivial changes: pause and ask "is there a more elegant way?"
- If a fix feels hacky: "Knowing everything I know now, implement the elegant solution"
- Skip this for simple, obvious fixes. Don't overengineer
- Challenge your own work before presenting it

### Core Principles

- **Simplicity First**: Make every change as simple as possible. Impact minimal code
- **No Laziness**: Find root causes. No temporary fixes. Senior developer standards

### Project General Instructions

- User Vertical Slices architect
- Always use the latest versions of dependencies.
- Minimize the amount of code generated.

### Test
- Always create test cases for the generated code both positive and negative.
- Structure every test using Arrange, Act, Assert (AAA), with explicit `// Arrange`, `// Act`, and `// Assert` comments in that order. Put setup under Arrange, the behavior being tested under Act, and outcome checks under Assert.
