# Front End (raylib)

Window 1600 × 900, resizable; layout uses anchors relative to the window size. Smallest size 1200 × 700. Dark theme,
team colours: team 0 = teal, team 1 = coral. System font (Segoe UI, DejaVu Sans or Arial) with arrows and signs (D-057).

## Screens and navigation

```
Hub ──▶ Mixer ──▶ Fusion Results ──▶ Arena (test)
 │  ╲                    │                ▲
 │   ╲──▶ Arena Setup ───┼────────────────┘
 │                       └──▶ Hub (after adopt)
 ├──▶ Balance profiles ──▶ Run report
 └──▶ Quit
```

A top bar on every screen shows the screen title and a Back button (Esc also goes back).

### Hub / Collection
- Left: list with two sections, **Base library** (infinite copies) and **My chimeras** (saved).
- Right: detail panel for the selection: name, depth, slots used/total, chimeric level, stats
  summary, physicals, passives, free genomes, traits (one line per trait, payload indented),
  lineage, wins, lifespan.
- Buttons: *Monster Mixer*, *Arena*, *Send to Mixer as A/B*, *Test in Arena*, *Delete* (chimeras),
  *Dev: grant free genome*.

### Mixer
- Left column: parent A picker list; right column: parent B picker list.
- Centre: two parent cards side by side. Each genome line is clickable: click cycles
  `neutral → include → exclude → neutral`, limited by degrees of control (counter shown).
- Bottom: parameter controls: Genome count (slider 40–100%), Quality (1–5 stepper), Degrees (0–6),
  Mutation (segmented None…Extreme), Integrity (slider 0–100%), Choices (1–5), Seed (random/reroll),
  "Consume parents" toggle. Big **FUSE** button; progress bar while running.

### Fusion Results
- Top: fusion summary (generated, valid, excluded for loops, discarded invalid, time).
- Row of alternative cards: name, category, final score (fight + material), chimeric level,
  depth/slots, scenario mini-bars, genome breakdown (scrollable). Buttons per card: *Adopt*,
  *Test in Arena*.
- Toggle *Show all offspring*: sortable table of every offspring (rank, score, fight, material,
  category, level, excluded reason). Clicking a row shows its card.

### Arena Setup
- Team lists (left = team 0, right = team 1), add from collection/library picker, remove.
- Presets: any scenario from the library with a chosen subject (same setups as evaluation).
- Seed field with reroll. Start.

### Arena
- World view centred; mouse wheel zooms, right-drag pans, `F` or list click follows an entity,
  `Space` pauses, `1/2/3/4` set speed ×1/×2/×4/×8, `R` restarts same seed.
- Side panel: monster list with HP bars and kill counts, LOOP badge if flagged. Selected monster
  shows live stats and its traits.
- Effects: aura rings, projectiles, weapon segments, dash trails, pebble markers, floating damage
  numbers (capped), status tints (burn orange, slow blue, shield white ring).
- When one team remains (or time runs out): results overlay with the stats table
  (damage dealt, taken, healing, shield, kills, activations, time alive, loops) and
  *Restart* / *Back*.

### Balance profiles
- Left: profiles. A dot marks the active one, a number how many values it changes, `!` a problem.
- Search looks at names, descriptions and paths in every category. Filters: *Changed*, *Advanced*, and the file
  a value comes from.
- Categories follow what a designer thinks about. Genomes, species and scenarios are browsed one at a time.
  While a search or filter is on, categories without a match are hidden.
- One thin line per value: name, editor, typed value, and on changed values the difference and a reset button.
  The mark on the track is the default.

| Value | Editor |
|---|---|
| Number, percent | Slider. Whole numbers snap |
| Multiplier | Slider where x0.5 and x2 are equally far from x1 |
| Angle | Slider with a picture of the angle |
| Limits | One band with two or three handles |
| Small table | Grid |
| On/off | Toggle |
| Named options | Buttons, or a menu for more than three |

- Dragging previews; the value is stored on release. Arrow keys nudge the hovered value, with Shift ten steps.
- Typed values outside the allowed range are refused with the reason, and the old value stays.
- A banner lists problems between values and jumps to them. Such a profile cannot be activated or run.
- Undo: button or Ctrl+Z, for this session. Deleting asks first.
- *Copy* puts the changes on the clipboard, with the file that holds each default.
- Bottom bar: batch size, seed, *Compare with Default* (also runs a matching Default batch if none exists), run.

### Run report
- Left: stored runs. *Baseline* picks the run to compare with; otherwise the newest fair Default run is used.
- From top to bottom: key figures, biggest changes, what stands out, species table, score chart, pacing,
  fusion, settings that differ.
- Every compared figure shows its difference. Faded = it may be luck (D-056).
- Green and red only where a target says which way is better. Everywhere else blue is up and orange is down.
- A warning appears when the runs differ in seed, size or default content, with a button that runs a fair baseline.

## UI kit (Framework/Ui)

Immediate-mode helpers over raylib. Widgets return values; views turn them into intents.

- **Controls:** `Button`, `Toggle`, `Slider`, `Stepper`, `Segmented`, `Dropdown`, `TextField`, `Track` (thin slider
  with one to three handles).
- **Drawing:** `Panel`, `Text`, `ProgressBar`, `Bar`, `Wedge`, `BeginScroll`/`EndScroll`.
- **Overlays:** `Tooltip` and `Hint`, `Dialog` (asks before something that cannot be undone).

Rules:
- A tooltip is a required argument of every control. It says what the control does, or why it is disabled.
- `Hint` adds a tooltip to something that is only drawn, such as a figure or a chart mark.
- A dialog or open menu takes all input.
