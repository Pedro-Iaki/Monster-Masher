using Chimera.App.Framework;
using Chimera.App.Presenters;
using Raylib_cs;

namespace Chimera.App.Views;

public sealed class MixerView : IView<MixerVm, MixerIntent>
{
    public void Draw(MixerVm vm, Ui ui, List<MixerIntent> intents)
    {
        var w = ui.Width;
        var h = ui.Height;
        TopBar.Draw(ui, "Monster Mixer", () => intents.Add(new MixerIntent.Back()));

        const float top = 64;
        const float listW = 250;
        var paramsH = 250f;
        var bodyH = h - top - paramsH - 20;

        var a = PickerListView.Draw(ui, new Rectangle(12, top, listW, bodyH), "mix-a", "Parent A", vm.LibraryA, vm.ChimerasA);
        if (a is not null) intents.Add(new MixerIntent.Pick(0, a.Ref));
        var b = PickerListView.Draw(ui, new Rectangle(w - listW - 12, top, listW, bodyH), "mix-b", "Parent B", vm.LibraryB, vm.ChimerasB);
        if (b is not null) intents.Add(new MixerIntent.Pick(1, b.Ref));

        var cardsX = 12 + listW + 10;
        var cardsW = w - 2 * (listW + 22);
        var cardW = (cardsW - 10) / 2;
        var cardA = new Rectangle(cardsX, top, cardW, bodyH);
        var cardB = new Rectangle(cardsX + cardW + 10, top, cardW, bodyH);
        DrawCard(ui, intents, cardA, vm.CardA, 0);
        DrawCard(ui, intents, cardB, vm.CardB, 1);
        if (ui.Button(new Rectangle(cardsX + cardW - 25, top + bodyH - 40, 60, 30), "<->", "Swap the two parents."))
            intents.Add(new MixerIntent.Swap());

        DrawParams(ui, intents, vm, new Rectangle(12, top + bodyH + 10, w - 24, paramsH));
    }

    private static void DrawCard(Ui ui, List<MixerIntent> intents, Rectangle r, MonsterCardVm? card, int slot)
    {
        if (card is null)
        {
            ui.Panel(r);
            ui.TextCentered($"Pick parent {(slot == 0 ? "A" : "B")} from the list", r, Theme.FontNormal, Theme.TextDim);
            return;
        }
        var clicked = MonsterCardView.Draw(ui, r, card, $"mix-card-{slot}", clickableGenomes: true);
        if (clicked != 0) intents.Add(new MixerIntent.ToggleGenome(slot, clicked));
    }

    private static void DrawParams(Ui ui, List<MixerIntent> intents, MixerVm vm, Rectangle r)
    {
        var p = vm.Params;
        ui.Panel(r, "Fusion parameters");
        var x = r.X + 16;
        var y = r.Y + 44;
        var colW = (r.Width - 32 - 300) / 4;

        var count = ui.Slider("count", new Rectangle(x, y, colW - 20, 44), "Final genome count", p.GenomeCountPct, p.MinGenomeCountPct, 1f, $"{p.GenomeCountPct:P0}",
            "How many genomes the offspring keeps, as a share of both parents' genomes.\nAt 100% it takes as many traits as its slots allow.");
        if (MathF.Abs(count - p.GenomeCountPct) > 0.004f) intents.Add(new MixerIntent.SetCount(count));
        var integrity = ui.Slider("integrity", new Rectangle(x, y + 60, colW - 20, 44), "Integrity", p.Integrity, 0, 1, $"{p.Integrity:P0}",
            "High: parent traits survive intact.\nLow: triggers, actions and modifiers are mixed freely.");
        if (MathF.Abs(integrity - p.Integrity) > 0.004f) intents.Add(new MixerIntent.SetIntegrity(integrity));

        x += colW;
        var q = ui.Stepper(new Rectangle(x, y, colW - 30, 44), "Quality", p.Quality, 1, p.MaxQuality, 
            "Intelligence of the fusion: how many offspring are generated and tested, and the top % band the alternatives are drawn from.", display: $"{p.Quality}  ({p.QualityInfo})");
        if (q != p.Quality) intents.Add(new MixerIntent.SetQuality(q));
        var c = ui.Stepper(new Rectangle(x, y + 60, colW - 30, 44), "Offspring choices", p.Choices, 1, p.MaxChoices, "How many alternatives you get to choose from.");
        if (c != p.Choices) intents.Add(new MixerIntent.SetChoices(c));

        x += colW;
        var d = ui.Stepper(new Rectangle(x, y, colW - 30, 44), "Degrees of control", p.Degrees, 0, p.MaxDegrees, 
            "Each degree lets you force one genome in or out.\nClick genome lines on the parent cards: include (+) → exclude (x) → neutral.", display: $"{p.DegreesUsed} / {p.Degrees} used");
        if (d != p.Degrees) intents.Add(new MixerIntent.SetDegrees(d));
        var consume = ui.Toggle(new Rectangle(x, y + 74, colW - 30, 24), "Consume saved parents", p.ConsumeParents,
            "Saved parents leave your collection when you adopt an offspring. Base monsters are never consumed.");
        if (consume != p.ConsumeParents) intents.Add(new MixerIntent.SetConsume(consume));

        x += colW;
        var m = ui.Segmented(new Rectangle(x, y, colW - 10, 44), "Mutation", p.MutationNames, p.Mutation, "Chance for each genome to change into something similar.");
        if (m != p.Mutation) intents.Add(new MixerIntent.SetMutation(m));
        ui.Text(p.MutationInfo, x, y + 50, Theme.FontSmall, Theme.TextDim);
        ui.Text($"Seed {p.Seed}", x, y + 78, Theme.FontSmall, Theme.TextDim);
        if (ui.Button(new Rectangle(x + 150, y + 72, 90, 26), "Reroll", "Pick another seed. The same seed, parents and parameters always give the same offspring.")) intents.Add(new MixerIntent.RerollSeed());

        var fuseRect = new Rectangle(r.X + r.Width - 290, r.Y + 44, 270, 64);
        if (vm.Running) ui.ProgressBar(fuseRect, vm.Progress, vm.ProgressText);
        else if (ui.Button(fuseRect, "FUSE", vm.Problems.Count == 0 ? "Generate offspring, test them in simulated fights and show the best." : string.Join(" ", vm.Problems), vm.Problems.Count == 0, primary: true)) intents.Add(new MixerIntent.Fuse());

        var infoY = r.Y + 160;
        ui.Text(vm.Preview, r.X + 16, infoY, Theme.FontSmall, Theme.TextDim);
        var problem = vm.Error ?? (vm.Problems.Count > 0 ? string.Join(" ", vm.Problems) : vm.Status);
        ui.Text(problem, r.X + 16, infoY + 24, Theme.FontNormal, vm.Error is not null ? Theme.Bad : Theme.Warn);
    }
}

/// <summary>Shared top bar with title and back button (Esc also goes back).</summary>
public static class TopBar
{
    public static void Draw(Ui ui, string title, Action back)
    {
        Raylib.DrawRectangle(0, 0, ui.Width, 52, Theme.PanelHeader);
        if (ui.Button(new Rectangle(12, 9, 90, 34), "← Back", "Esc: go back.") || (Raylib.IsKeyPressed(KeyboardKey.Escape) && !ui.EscapeConsumed)) back();
        ui.Text(title, 120, 13, Theme.FontLarge, Theme.Text);
    }
}
