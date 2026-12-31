# Feedback: Gameplay and simulation rules

What the game does: genomes, tests/scenarios, behavior alternatives.

Index of all feedback: [README.md](README.md).

---

## FB-03 · `test-scenarios`

**Summary:**
- Add room formats beyond the single rectangle: obstacles in the middle, triangular or trapezoidal rooms, ellipses, etc., because performance may vary with the shape.
- Treat these as extra tests, and make the test count configurable to find the design sweet spot.
- For v1, include as many unbiased tests of gameplay viability as possible. The designer will trim and select later.

**Original:**
> Besides a single rectangular room, other formats that test different scenarios such as obstacles in the middle, triangular or trapezoidal rooms, elipses, etc. should be considered. This is because performance may vary. These and other tests are additions that can be considered as extra tests, test count should be configurable so we can find the sweet spot in design. For this first version its important to have as many tests that prove gameplay viable-ness without bias as possible, the designer will trim the fat latter selection the appropriate ones.

---

## FB-04 · `genome-everything`

**Summary:**
- Contact damage is a physical genome whose default is 1. The same applies to knockback.
- Apply this pattern fully: no description of a ball's or entity's behavior should exist outside genomes.
- Having many genomes is fine, since most will be hidden by default.

**Original:**
> Contact damage is a physical genome, 1 contact damage is the default of that genome. The same applies to knockback. Make sure this pattern is applied fully, no description of a ball`s behavior or entity should exist that isn`t a genome, having too many is not a big issue since most  will be hidden by default.

---

## FB-05 · `design-toggles`

**Summary:**
- "Timer -> strike" has two alternatives:
  - (a) The raw strike doesn't work as is: something like "pulse" is blacklisted from triggers that pass no location info.
  - (b) It can happen, but it targets a random direction around the character at a fixed distance, like a random punch.
- Aiming modifiers could make (b) less random, so this kind of behavior must account for them.
- Test both. Leave this kind of decision to designers via a toggleable options list that switches between two alternatives.
- Once a choice is made, no leftover code should remain.
- The options list can live in the future tooling interface with the other designer options (see FB-02).

**Original:**
> Timer -> strike has 2 alternatives: the raw ‘strike’ action wont work without being something like ‘pulse’ is either blacklisted from triggers that pass no location info, or they can happen but the target is a random direction around your character at a fixed distance (like a random punch). Aiming modifiers could make this not be fully random, so this type of behavior must take into consideration these things.
> Both of these scenarios should be tested and that type of design decision should be left to the designers themselves, in these cases implement a toggleable options list for these cases where we can switch functionality between two alternatives. In a way that leaves no leftover code when we decide which to go with. This list can go into the future tooling interface with relevant designer options.

---

## FB-15 · `genome-everything`

**Summary:** Monster homing degree (steering toward enemies) should be a physical genome, with a lower default than the current value. Related to FB-04.

**Original:**
> Additional feedback: monster homing degree should be a physical genome as well, with a lower default than current.

---

## FB-16 · `global-passives`

**Summary:** Passive genomes can also be global modifiers that affect everything the monster does. Example: "burning actions" makes every action the monster performs apply burn. Names are descriptive placeholders.

**Original:**
> passive genomes can also be global modifiers. things like "burning actions" makes every action it performs apply burn. keep in mind these name are descriptive placeholders.
