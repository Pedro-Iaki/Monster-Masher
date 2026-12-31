# Feedback: Designer tooling

Tooling UI, balance profiles, data exploration, designer-facing options.

Index of all feedback: [README.md](README.md).

---

## FB-02 · `tooling-ui`

**Summary:** Besides the game GUI, build a tooling UI for designers. They must be able to add and edit content, and change config values such as save paths, balance numbers and project-specific parameters.

**Original:**
> Besides GUI, we also need a solution to build tooling UI for designers. They must be able to add and edit content, as well as change config values for things like save paths, balance numbers, or project specific parameters.

---

## FB-14 · `designer-tools`

**Summary:**
- Build designer tools that answer particular questions:
  - running simulations under different balance profiles
  - a monster manual editor
  - a graph section (e.g. chimeric level vs fight strength) where any variables can be matched and the graph type chosen, essentially a data explorer like Databricks
- SQL or other query languages are acceptable. Simulation batch data would then need to be collected and handled.
- If a database is used: SQLite, a single isolated database with some controls, not a whole pipeline.
- Don't do it just because it was mentioned; evaluate its value proposition.

**Original:**
> To strengthen the game designer`s toolkit, we should create several tools for them that answer particular questions, things such as running simulations under different balance profiles, a monster manual editor, a graph section where we can make things like chimeric level – fight strength and so on, being able to match several variables to others and choose the graph type, essentially a data explorer somewhat like databricks has. Using SQL or other languages for this is fine, in which case data from a simulation batch must be collected and handled (if this is the case, use sqlite no need to make a whole pipeline for this or invest too much effort into it, just a single isolated database with some controls is fine) but don’t do so only because I mentioned it, actually evaluate its value proposal.

---

## FB-17 · `balance-profiles`

**Summary:** The profile settings lack knockback and area/range configs. This may be a gap in the game itself; regardless, they should be configurable as global modifiers, e.g.:
- a global modifier to action ranges
- one for trigger ranges
- one for aiming degrees (see FB-15)
- global contact knockback, global projectile knockback, global weapon knockback, and so on

**Original:**
> the profile settings lack knockback and area/range related configs, this may be a lack in the game itself as is, regardless that should be configurable like a global modifier to ranges of actions, one for triggers, another one for aiming degrees (as mentioend before in another feedback), global contact knockback, global projectile knockback, global weapon knockback, and so on.

---

## FB-18 · `balance-profiles`

**Summary:** Options to customize formulas (not only numbers) are good additions to profiles.

**Original:**
> Options to customize formulas as well are good additions.

---

## FB-19 · `balance-profiles`

**Summary:** Profiles can't customize specific game content yet, e.g. changing numbers for some species or genomes.

**Original:**
> Customizing specific game content seems to be missing as well (changing numbers for some species  or genomes for example)

---

## FB-20 · `behavior-toggles`

**Summary:** Toggleable behavior should have its own section in profiles. Examples: default weapon tangibility, weapon destruction enabled, weapon flipping on hit. The examples are about weapons, but toggles can cover any behavior or gameplay change under test. Related to FB-05.

**Original:**
> toggleable behavior like default weapon tangibility, weapon destruction enabled, weapon flipping on hit, should also have a section. Granted these examples all talk about weapons but toggleable behavior can be a lot of things and gameplay changes/testing
