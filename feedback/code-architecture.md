# Feedback: Code and architecture

Code quality, data structures, libraries, simulation architecture.

Index of all feedback: [README.md](README.md).

---

## FB-09 · `code-cleanup`

**Summary:** Unused `using` for genomes in `content/balanceconfig.cs`.

**Original:**
> Unused ‘using genomes;’ in content/balanceconfig.cs

---

## FB-10 · `records`

**Summary:** ContentDatabase looks like it could be a record. Why not here? The same goes for ContentDtos.

**Original:**
> Content database seems like it could be a record instead, why not in this case? The same goes for contentdtos

---

## FB-12 · `data-oriented-sim`

**Summary:** The OOP approach is easier to read and work with at points, but running the simulation should use a data-oriented technology stack.

**Original:**
> While this OOP approach is easier to read and work with at points, running the simulation should use a Data oriented technology stack approach,

---

## FB-13 · `libraries`

**Summary:**
- Some solutions are too in-house, e.g. the physics system.
- Review whether viable, compatible and safe libraries exist for several systems.
- Less code means faster future prompts and lower complexity. Points of failure move into the library black boxes, and those libraries handle maintenance.

**Original:**
> Some solutions can be too in-house. The physics system for example. I cannot feasible look at every single scenario to judge this but its worth reviewing whether viable compatible and safe libraries exists for several of our systems. Less code is often better as future prompts will be faster, complexity goes down, points of failure go towards these library black boxes, and maintenance is handled by them.
