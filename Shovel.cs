using Triforge.Api;

namespace KeepTheShovel;

/// <summary>The shovel as an item of its own. The digging is the game's.</summary>
internal sealed class Shovel : ModItemType
{
    // The game's own number for "the shovel alone", in its list of the items Link can use (8 is the shovel or the flute).
    private const byte GameShovel = 21;

    private readonly Action _starting;
    private ModImage _icon;

    public Shovel(Action starting) => _starting = starting;

    public override string Id => "Shovel";
    public override string Name => "        SHOVEL";    // two lines of 8 letters: the second, clear of the icon, as the flute's
    public override int Cooldown => 0;    // the digging itself keeps Link busy

    // The player's own game draws it: the mod holds no picture of the game.
    public override ModImage Icon => _icon ??= Game.Items[ItemId.Flute].IconAt(1, fromGameData: true);

    // Called just before the game runs the item in Link's hand: it is told that this is the shovel, then does the rest
    // (the same animation, earth, sounds and finds) until Link is done.
    public override void Use(ItemUse use)
    {
        if (use.Button != Buttons.Y) return;
        _starting();
        Game.Memory.current_item_active = GameShovel;
    }
}
