---
name: add-testable-parameter
description: Expose a value (or behavior) of the Chimera prototype as a testable parameter, so designers can change it in balance profiles and compare it in batch runs. Use after adding a feature that has tunable values, or when the user asks to make something configurable/testable.
---

# Add a testable parameter

Goal: no gameplay value is hard-coded. Every tunable value can be changed in a balance profile in the app,
and its effect measured with a batch run. Rules: constitution P4, decisions D-049…D-053. Related feedback:
FB-04, FB-05, FB-17…FB-20 (`feedback/`).

## 1. Decide where the value lives

| Kind | Where |
|---|---|
| Global number used by several systems | `content/balance.json` + `BalanceConfig` |
| Number that belongs to one piece of code | A `[TuneGroup]` class beside that code |
| Number of a genome, species or scenario | Its JSON file. Already tunable |
| New numeric key in a genome's `params` | `[TuneKey]` line on `GenomeDto.Params` in `ContentDtos.cs` |
| Per-monster behavior | A genome (FB-04, FB-15), see the `add-genome` skill |
| On/off behavior, or one of several alternatives | A `bool` or `enum` property, same places as numbers |

Prefer **multipliers with default 1** for global modifiers, applied at the single place the value is computed.
Do not fake on/off values as 0/1 numbers.

## 2. Declare it with `[Tune]`

`[Tune]` is the only registration. The editor, tooltips, checks and reports pick it up from there.

```csharp
[TuneGroup("damage")]                       // only for classes beside code; path: code.damage.burnTickS
public sealed class DamageTuning
{
    [Tune("Burn tick interval", TuneCategory.Combat, Min = 0.1, Max = 2, Unit = "s",
        Help = "Seconds between burn damage ticks. Shorter = smoother, and more on-damaged triggers.")]
    public float BurnTickS { get; init; } = 0.5f;
}
```

- **Name:** what a designer would call it. Not the property name.
- **Help:** what it changes, what 0 or 1 mean, and which value it works together with.
- **Min, Max:** hard range. Outside it the game breaks, so the value is refused.
- **NormalMin, NormalMax:** where the slider runs. Values outside are allowed and marked unusual.
- **Shares:** `Unit = "%", DisplayScale = TuneAttribute.Percent`. **Angles in radians:** `Unit = "°",
  DisplayScale = TuneAttribute.Degrees`.
- **Limits that belong together:** the same `Band`, with `Part = BandPart.Low / Middle / High`.
- **Advanced:** for loop guards, caps and similar. **Locked:** only if changing it breaks determinism.

For `balance.json`, also add the key with the same value to the file (camelCase). The JSON value wins.

## 3. Read it from the content of the current run

- Simulation: `world.Balance` or `world.Content.Tuning.Get<DamageTuning>()`. Fusion: `content.Balance`, `content.Tuning`.
- Never copy it into a `const` or static, and never read it from a cached default: every profile has its own set.
- Objects that keep a value from their constructor must be rebuilt when `ContentProvider.Current` changes
  (see `MonsterCardBuilder`, `FusionController.Engine`).
- If two values only make sense together (a monster must fit in the arena), add a check in `TuneOverrides`.

## 4. Verify

1. Tests in `tests/Chimera.Balance.Tests` already check that every value has a name, help, category and valid
   range, and that extreme allowed values load. Add a behavior test when the value changes behavior: an override
   must change the outcome in a test world (see `GlobalModifierTests`).
2. A new default must not change fights unless that is the point.
3. `verify` skill. In the app: *Balance profiles*, search for the value, change it, *Run batch*, open the report.

A new kind of editor needs one method and one registry line in `src/Chimera.App/Views/ValueEditors.cs`, plus a
`TuneEditor` entry.

## 5. Not supported

Free-form formulas (FB-18). Offer named alternatives as an `enum` instead.

## 6. Record it

- `.spec/decisions.md`: a `D-xxx` if the default or its meaning was a choice (mark it *placeholder* if it is
  meant to be tuned).
- `.spec/design/*.md`: update the table or formula that mentions the value.
