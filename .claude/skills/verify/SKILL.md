---
name: verify
description: Build, test and visually verify the Chimera prototype (including screenshots of the raylib app, on Windows or Linux).
---

# Verify

Run from the repo root. `<tmp>` is a folder outside the repo, such as the session's scratchpad.

1. Build: `dotnet build Chimera.sln` (0 warnings).
2. Tests, all three can run at the same time after the build:
   - `dotnet test tests/Chimera.Core.Tests --no-build`
   - `dotnet test tests/Chimera.Balance.Tests --no-build`
   - `dotnet test tests/Chimera.App.Tests --no-build`
3. Lab: `dotnet run --project tools/Chimera.Lab -c Release -- --fusions 5 --out <tmp>/lab`.
4. Screenshots without a human: `dotnet run --project src/Chimera.App -- --screenshot-tour <tmp>/tour`
   - Walks through every screen with injected intents and scripted mouse input, saves about 30 PNGs in half a
     minute, then exits. Look at the PNGs with the Read tool.
   - The output must not contain "timeout" or "cannot inject".
   - Add `--size 1200x700` for the smallest window. Both sizes can run at the same time in separate folders.
   - It uses its own collection, profiles and runs inside the folder, and empties those first.
5. By hand: `dotnet run --project src/Chimera.App`.

The app needs a display. On Linux without one, set `DISPLAY` to a running X server (for example `:1`).

After changing simulation or fusion code that should not change results, compare fights for fixed seeds with the
code from before the change.
