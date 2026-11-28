using System.Collections.Generic;
using System.Linq;
using Terraria;

namespace MobileDetect;

readonly record struct SignSpot(int X, int Y)
{
    public static IEnumerable<SignSpot> AtHips(Player player)
    {
        int fx = (int)(player.Center.X / 16f), fy = (int)(player.Center.Y / 16f);
        return from y in new[] { fy - 1, fy }
               from x in new[] { fx - 1, fx }
               let spot = new SignSpot(x, y)
               where spot.IsUsable
               select spot;
    }

    bool IsUsable => WorldGen.InWorld(X, Y, 12) && !Tiles(Y).Any(IsFloor);

    IEnumerable<ITile> Tiles(int top)
    {
        for (int x = X; x <= X + 1; x++)
            for (int y = top; y <= top + 1; y++)
                yield return Main.tile[x, y];
    }

    static bool IsFloor(ITile t) => t.active() && (Main.tileSolid[t.type] || Main.tileSolidTop[t.type]);
}
