using Triforge.Api;

namespace KeepTheShovel;

/// <summary>Rupees and hearts now and then in the holes Link digs, as on the Game Boy Advance.</summary>
internal sealed class Finds
{
    private const string Key = "findChance";    // in eighths

    // What a find is, in 20ths. The Game Boy Advance's own numbers are not known: these are the mod's.
    private static readonly (PickupId What, int Share)[] Table =
        { (PickupId.GreenRupee, 10), (PickupId.Heart, 6), (PickupId.BlueRupee, 3), (PickupId.RedRupee, 1) };

    private static readonly string[] Names =
        { "1/8 (12.5%)", "2/8 (25%)", "3/8 (37.5%)", "4/8 (50%)", "5/8 (62.5%)", "6/8 (75%)", "7/8 (87.5%)", "8/8 (100%)" };

    private readonly ModSettings _settings;

    public Finds(ModSettings settings) => _settings = settings;

    private int Eighths
    {
        get => Math.Clamp(_settings.Get(Key, 1), 1, 8);
        set => _settings.Set(Key, value);
    }

    public ModMenu Menu() => new ModMenu("Keep the Shovel")
        .Choice("Drop rate", Names, () => Eighths - 1, v => Eighths = v + 1,
            "How often a hole you dig holds rupees or a heart. The digging game keeps its own prizes.");

    /// <summary>Link has dug there.</summary>
    public void Dug(int x, int y)
    {
        if (Game.Random.Next(8) >= Eighths) return;
        int roll = Game.Random.Next(Table.Sum(t => t.Share));
        var what = Table.First(t => (roll -= t.Share) < 0).What;
        var facing = Game.Link.Facing;
        // Thrown out of the hole as the digging game throws its prizes.
        var find = Game.Pickups[what].Spawn(x & ~15, y & ~15, s =>
        {
            s.VelocityX = facing == Facing.Left ? -16 : facing == Facing.Right ? 16 : 0;
            s.VelocityY = facing == Facing.Up ? -16 : facing == Facing.Down ? 16 : 0;
            s.VelocityZ = 24;
            s.Floor = 0;
            s.StunTimer = 255;                                   // how long it lies there
            Game.Memory.Set_sprite_delay_aux4(s.Slot, 48);       // not taken before it is seen
        });
        if (find != null) Game.Sound.PlayEffect(SoundEffect.Pop);
    }
}
