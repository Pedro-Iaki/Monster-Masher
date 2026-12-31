using Chimera.App.Framework;
using Chimera.App.Presenters;
using Raylib_cs;

namespace Chimera.App.Views;

public sealed class HubView : IView<HubVm, HubIntent>
{
    public void Draw(HubVm vm, Ui ui, List<HubIntent> intents)
    {
        var w = ui.Width;
        var h = ui.Height;
        ui.Text("CHIMERA", 24, 18, Theme.FontTitle, Theme.Text);
        ui.Text("Monster fusion prototype", 200, 28, Theme.FontNormal, Theme.TextDim);
        ui.Text($"Balance: {vm.ActiveProfile}", 450, 28, Theme.FontNormal, vm.ActiveProfile == "Default" ? Theme.TextDim : Theme.Good);

        if (ui.Button(new Rectangle(w - 770, 16, 200, 44), "Balance profiles", "Change game values, test them in simulated fights and compare the results.")) intents.Add(new HubIntent.OpenProfiles());
        if (ui.Button(new Rectangle(w - 560, 16, 200, 44), "Monster Mixer", "Fuse two monsters into a new one.", primary: true)) intents.Add(new HubIntent.OpenMixer());
        if (ui.Button(new Rectangle(w - 350, 16, 200, 44), "Arena", "Set up a fight and watch it.")) intents.Add(new HubIntent.OpenArena());
        if (ui.Button(new Rectangle(w - 140, 16, 116, 44), "Quit", "Close the game. Your collection is already saved.")) intents.Add(new HubIntent.Quit());

        var top = 76f;
        var listRect = new Rectangle(24, top, 340, h - top - 60);
        var picked = PickerListView.Draw(ui, listRect, "hub-list", "Collection", vm.Library, vm.Chimeras);
        if (picked is not null) intents.Add(new HubIntent.Select(picked.Ref));

        var cardRect = new Rectangle(380, top, w - 380 - 24 - 230, h - top - 60);
        if (vm.Card is not null) MonsterCardView.Draw(ui, cardRect, vm.Card, "hub-card");
        else ui.Panel(cardRect, "Nothing selected");

        var bx = cardRect.X + cardRect.Width + 14;
        var by = top;
        void Action(string label, HubIntent intent, string tip, bool enabled = true)
        {
            if (ui.Button(new Rectangle(bx, by, 216, 36), label, tip, enabled)) intents.Add(intent);
            by += 44;
        }
        Action("Use as parent A", new HubIntent.SendToMixer(0), "Open the mixer with this monster as the first parent.", vm.Card is not null);
        Action("Use as parent B", new HubIntent.SendToMixer(1), "Open the mixer with this monster as the second parent.", vm.Card is not null);
        Action("Test in arena", new HubIntent.TestInArena(), "Set up a duel with this monster.", vm.Card is not null);
        by += 10;
        Action("Delete chimera", new HubIntent.Delete(), vm.SelectionIsChimera ? "Delete this chimera from your collection. Asks first." : "Base monsters cannot be deleted.", vm.SelectionIsChimera);
        Action("Dev: grant free genome", new HubIntent.GrantFree(), vm.SelectionIsChimera
            ? "Free genomes normally come from eggs (future).\nThis dev tool grants one so their fusion rules can be tested." : "Only chimeras can receive free genomes.", vm.SelectionIsChimera);

        ui.Text(vm.Status, 24, h - 46, Theme.FontSmall, Theme.Warn);
        ui.Text($"Save file: {vm.SavePath}", 24, h - 26, Theme.FontSmall, Theme.TextFaint);

        if (vm.ConfirmDelete is not null && ui.Dialog("Delete chimera", vm.ConfirmDelete, "Delete") is { } yes) intents.Add(new HubIntent.AnswerDelete(yes));
    }
}
