using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.ID;

namespace MobileDetect;

readonly record struct SignSpot(int X, int Y)
{
    public (int X, int Y) Key => (X, Y - 2);

    public static IEnumerable<SignSpot> AtFeet(Player player)
    {
        int fx = (int)(player.Bottom.X / 16f), fy = (int)((player.Bottom.Y - 4f) / 16f);
        return from y in new[] { fy - 1, fy }
               from x in new[] { fx - 1, fx }
               let spot = new SignSpot(x, y)
               where spot.IsUsable
               orderby spot.HasVine
               select spot;
    }

    bool IsUsable => WorldGen.InWorld(X, Y, 12) && !Tiles(Y).Any(IsFloor) && !Tiles(Y - 2).Any(IsSign);

    bool HasVine => Tiles(Y).Any(t => t.active() && TileID.Sets.IsVine[t.type]);

    IEnumerable<ITile> Tiles(int top)
    {
        for (int x = X; x <= X + 1; x++)
            for (int y = top; y <= top + 1; y++)
                yield return Main.tile[x, y];
    }

    static bool IsFloor(ITile t) => t.active() && (Main.tileSolid[t.type] || Main.tileSolidTop[t.type]);

    static bool IsSign(ITile t) => t.active() && Main.tileSign[t.type];
}
