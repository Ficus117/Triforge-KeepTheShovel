using Triforge.Api;

namespace KeepTheShovel;

/// <summary>A small shovel of the mod's own drawing, for the two ways the game cannot show.</summary>
internal static class ToolPicture
{
    public const int Width = 8, Height = 16;

    private static readonly string[] Rows =
    {
        "kkkkkkkk", "kwwwwwbk", "kkkwbkkk", "..kwbk..", "..kwbk..", "..kwbk..", "..kwbk..", "..kwbk..",
        "kkkkkkkk", "klllssdk", "klsssddk", "klsssddk", "klsssddk", ".klssdk.", "..ksdk..", "...kk...",
    };

    public static ModImage Raised { get; } = Draw(Height);
    public static ModImage InGround { get; } = Draw(10);    // the blade's end is under the earth

    private static ModImage Draw(int rows)
    {
        var px = new uint[Width * Height];
        for (int y = 0; y < rows; y++)
            for (int x = 0; x < Width; x++)
                px[y * Width + x] = Rows[y][x] switch
                {
                    'k' => 0xff181418, 'w' => 0xff50a0d8, 'b' => 0xff305890,
                    'l' => 0xfff8f0e8, 's' => 0xffc8b8a8, 'd' => 0xff887868, _ => 0u,
                };
        return new ModImage(Width, Height, px);
    }
}
