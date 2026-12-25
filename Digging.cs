using Triforge.Api;

namespace KeepTheShovel;

/// <summary>
/// Digging up and down, as on the Game Boy Advance. The original always digs beside Link: when he faces up or down it digs
/// to his right. The game still does the digging; it is only told, for the one moment the blade strikes, that Link stands
/// where that ground is under it.
/// </summary>
internal sealed class Digging
{
    private const byte SwingsShovel = 1;        // link_position_mode
    private const byte Strike = 1, StrikeFrames = 18;

    // From Link's place to the ground the game digs, by the way he faces (the original's), and to the ground wanted
    private const int GameX = 19, GameY = 22, AheadX = 8, AboveY = -4, BelowY = 32;

    // The ground the game lets the shovel into (Overworld_ToolAndTileInteraction)
    private static readonly HashSet<ushort> Soft = new() { 0x34, 0x35, 0x71, 0xDA, 0xE1, 0xE2, 0xF8, 0x10D, 0x10E, 0x10F };

    private bool _posed, _moved;
    private ushort _x, _y;

    private static bool IsDigging => !Game.World.IsIndoors && Game.Memory.link_position_mode == SwingsShovel;
    private static bool UpOrDown => Game.Link.Facing is Facing.Up or Facing.Down;

    /// <summary>The ground Link digs now (world pixels).</summary>
    public static (int X, int Y) Target
    {
        get
        {
            int x = Game.Memory.link_x_coord, y = Game.Memory.link_y_coord;
            return Game.Link.Facing switch
            {
                Facing.Up => (x + AheadX, y + AboveY),
                Facing.Down => (x + AheadX, y + BelowY),
                Facing.Left => (x, y + GameY),
                _ => (x + GameX, y + GameY),
            };
        }
    }

    /// <summary>The shovel is about to be used: Link stands from the first frame.</summary>
    public void Prepare()
    {
        if (Game.World.IsIndoors || !UpOrDown || _posed || Game.Link.Pose != null) return;
        Game.Link.Pose = BodyPose.Walking;
        _posed = true;
    }

    /// <summary>Before each frame of the game.</summary>
    public void BeforeFrame()
    {
        if (!IsDigging || !UpOrDown || !Game.World.IsPlaying) return;
        var m = Game.Memory;
        // The game counts down to the strike: it comes in this frame.
        if (m.link_var30d != 0 || m.link_delay_timer_spin_attack != 0) return;
        var (x, y) = Target;
        if (IsSoft(x, y))
        {
            (_x, _y, _moved) = (m.link_x_coord, m.link_y_coord, true);
            m.link_x_coord = (ushort)(x - GameX);
            m.link_y_coord = (ushort)(y - GameY);
        }
        else
        {
            // Hard ground: the strike is played here, or the game would dig beside Link.
            m.link_var30d = Strike;
            m.player_handler_timer = Strike;
            m.link_delay_timer_spin_attack = StrikeFrames + 1;
            Game.Sound.PlayEffect(SoundEffect.Tink);
        }
    }

    /// <summary>Link back in his place: as soon as the earth is turned, and in any case at the end of the frame.</summary>
    public void PutLinkBack()
    {
        if (!_moved) return;
        _moved = false;
        Game.Memory.link_x_coord = _x;
        Game.Memory.link_y_coord = _y;
    }

    /// <summary>After each frame: the game has no picture of Link digging up or down, he stands and the shovel is drawn before him.</summary>
    public void AfterFrame()
    {
        PutLinkBack();
        bool show = IsDigging && UpOrDown;
        if (show) Prepare();
        else if (_posed)
        {
            Game.Link.Pose = null;
            _posed = false;
        }
        if (!show || !_posed) return;
        var (x, y) = Target;
        bool inGround = Game.Memory.link_var30d == Strike;
        int top = y - ToolPicture.Height + (inGround ? 4 : 0) + (Game.Link.Facing == Facing.Up ? 4 : 0);
        Game.Graphics.DrawWorldStanding(inGround ? ToolPicture.InGround : ToolPicture.Raised, 0, x - ToolPicture.Width / 2, top, y + (Game.Link.Facing == Facing.Down ? 2 : 0));
    }

    // The 16 x 16 tile there, where the game looks it up
    private static bool IsSoft(int x, int y)
    {
        var m = Game.Memory;
        int column = (x & m.tilemap_location_calc_mask) >> 3, row = y & m.tilemap_location_calc_mask;
        int place = ((row - m.overworld_offset_base_y) & m.overworld_offset_mask_y) * 8 + ((column - m.overworld_offset_base_x) & m.overworld_offset_mask_x);
        return Soft.Contains(m.Get_overworld_tileattr((ushort)place >> 1));
    }
}
