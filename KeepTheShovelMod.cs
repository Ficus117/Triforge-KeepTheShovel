using Triforge.Api;

namespace KeepTheShovel;

/// <summary>
/// The game keeps the shovel and the flute in one place of the game file (1: shovel, 2: flute, 3: flute with its bird), so
/// the flute takes the shovel's place. That place is left to the flute, and the shovel becomes an item of its own.
/// </summary>
public sealed class KeepTheShovelMod : Mod
{
    public override string Id => "KeepTheShovel";
    public override string Name => "Keep the Shovel";
    public override Version Version => new(1, 1, 1);
    public override string Author => "Ficus117";
    public override string Description =>
        "Keep both the shovel and the flute: the flute no longer takes the shovel's place.\n" +
        "\n" +
        "- Once you have the flute, the shovel is an item of its own, on the second page of the item menu (go right past the last item). With the Enhanced inventory mod, it is in the ring.\n" +
        "- Dig up and down too, not only to the sides.\n" +
        "- Holes now and then hold a rupee or a heart. You choose how often in Options > Mods, from 1 hole in 8 (at first) to every hole.\n" +
        "- Works in a game already started: if you have the flute, the shovel comes back at once.\n" +
        "\n" +
        "GOOD TO KNOW\n" +
        "- The digging game keeps its own prizes.\n" +
        "- With shuffled items, you have the shovel only if you really found it.\n" +
        "- Digging up and down and finding things in holes are inspired by the Game Boy Advance version. The odds are this mod's own.";

    // Kept with the game file
    private const string Seen = "seen";                  // the file was looked at once
    private const string HadShovel = "hadShovel";        // Link got the shovel at some time
    private const string GroveEmptied = "groveEmptied";  // the flute was dug up

    private const byte SecretFoundSound = 27;

    private ModFileData _file;
    private Shovel _shovel;
    private readonly Digging _digging = new();
    private Finds _finds;

    public override void LoadServer(ModServer server) { }

    public override void Load(ModContext context)
    {
        _file = context.FileData;
        _shovel = context.RegisterItem(new Shovel(_digging.Prepare));
        _finds = new Finds(context.Settings);
        context.AddMenu("Settings", _finds.Menu);
        Game.Events.Frame.Starting.Subscribe(_ => _digging.BeforeFrame());
        Game.Events.Frame.Ended.Subscribe(_ =>
        {
            _digging.AfterFrame();
            Update();
        });
        Game.Events.Player.ItemUsing.Subscribe(e =>
        {
            if (e.Item == ItemId.Flute && Game.Items[ItemId.Flute].Level == 1) _digging.Prepare();
        });
        Game.Events.Player.ItemGiving.Subscribe(e =>
        {
            if (e.Original == ReceiptId.Flute && InGrove) _file.Set(GroveEmptied, true);
        });
        Game.Events.World.GroundDug.Subscribe(_ => Dug());
    }

    // Every value is put in the file's data as it changes: nothing is left to add.
    public override void OnSaving(ModFileData data) { }

    private static bool InGrove => !Game.World.IsIndoors && Game.World.Area == AreaId.HauntedGrove;

    private void Update()
    {
        LeaveGroveEmpty();
        if (!Game.World.IsPlaying) return;
        int level = Game.Items[ItemId.Flute].Level;

        // A game started without the mod that has the flute: in the game, only the shovel leads to it.
        if (!_file.Get(Seen, false))
        {
            _file.Set(Seen, true);
            if (level >= 2)
            {
                _file.Set(HadShovel, true);
                _file.Set(GroveEmptied, true);
            }
        }
        if (level == 1 && !_file.Get(HadShovel, false)) _file.Set(HadShovel, true);

        bool wanted = level >= 2 && _file.Get(HadShovel, false) && !AnotherModGaveOne();
        if (wanted == Game.Items.Mods.Has(_shovel)) return;
        if (wanted) Game.Items.Mods.Give(_shovel);
        else Game.Items.Mods.Take(_shovel);
    }

    private void Dug()
    {
        _digging.PutLinkBack();
        bool flutePlace = Game.Actors.Ancillas.Any(a => a.Id == AncillaId.Flute);
        LeaveGroveEmpty();
        if (flutePlace || Game.World.IsIndoors || Game.Memory.is_archer_or_shovel_game != 0) return;
        var (x, y) = Digging.Target;
        _finds.Dug(x, y);
    }

    // The Randomizer has a shovel item of its own.
    private bool AnotherModGaveOne() =>
        Game.Items.Mods.Owned.Any(i => i != _shovel && i.Name.Trim().Equals("SHOVEL", StringComparison.OrdinalIgnoreCase));

    // The game never thought of a shovel used after the flute was found: its place would give a second flute, one without the
    // bird, in place of Link's. It is taken out in the frame it comes, before it is seen or heard.
    private void LeaveGroveEmpty()
    {
        if (!InGrove || !_file.Get(GroveEmptied, false)) return;
        bool any = false;
        foreach (var flute in Game.Actors.Ancillas.Where(a => a.Id == AncillaId.Flute).ToList())
        {
            flute.Remove();
            any = true;
        }
        if (any && (Game.Memory.sound_effect_2 & 63) == SecretFoundSound) Game.Memory.sound_effect_2 = 0;
    }
}
