using System;
using System.Collections.Generic;
using System.IO;
using Terraria;
using Terraria.DataStructures;
using TShockAPI;

namespace MobileDetect;

static class TilePacket
{
    const ushort SignTile = 55, DirtTile = 0, WoodWall = 4;
    const short WallSignFrameX = 144, AltFrameY = 36;
    const byte Margin = 5;

    public static byte[] Sign(SignSpot spot) => Build(spot.X, spot.Y - 2, 2, 4, (w, x, y, tile) =>
    {
        if (y >= spot.Y)
            WriteSign(w, tile, x - spot.X, y - spot.Y);
        else if (!tile.active() && tile.liquid == 0)
            WriteGuard(w, tile);
        else
            WriteTile(w, tile);
    });

    public static byte[] Restore(SignSpot spot)
    {
        var (x0, y0, x1, y1) = Around(spot);
        return Build(x0, y0, x1 - x0 + 1, y1 - y0 + 1, (w, _, _, tile) => WriteTile(w, tile));
    }

    public static IEnumerable<int> EntitiesAround(SignSpot spot)
    {
        var (x0, y0, x1, y1) = Around(spot);
        for (int x = x0; x <= x1; x++)
            for (int y = y0; y <= y1; y++)
                if (TileEntity.ByPosition.TryGetValue(new Point16(x, y), out var entity))
                    yield return entity.ID;
    }

    static (int, int, int, int) Around(SignSpot spot) => (
        Math.Max(1, spot.X - Margin), Math.Max(1, spot.Y - 2 - Margin),
        Math.Min(Main.maxTilesX - 2, spot.X + 1 + Margin), Math.Min(Main.maxTilesY - 2, spot.Y + 1 + Margin));

    static void WriteSign(BinaryWriter w, ITile t, int i, int j)
    {
        bool wall = t.wall > 0;
        byte wallColor = wall ? t.wallColor() : (byte)0;
        w.Write((byte)(1 | 4));
        w.Write((byte)(wallColor > 0 ? 8 : 0));
        w.Write(wall ? WallFlags(t) : (byte)8);
        if (wallColor > 0) w.Write(wallColor);
        w.Write(SignTile);
        w.Write((short)(WallSignFrameX + i * 18));
        w.Write((short)(AltFrameY + j * 18));
        w.Write(wall ? t.wall : WoodWall);
    }

    static void WriteGuard(BinaryWriter w, ITile t)
    {
        bool wall = t.wall > 0;
        byte wallColor = wall ? t.wallColor() : (byte)0;
        w.Write((byte)(1 | 128 | (wall ? 4 : 0)));
        w.Write((byte)(wallColor > 0 ? 8 : 0));
        w.Write((byte)(4 | (wall ? WallFlags(t) : 0)));
        if (wallColor > 0) w.Write(wallColor);
        w.Write(DirtTile);
        if (wall) w.Write(t.wall);
    }

    static byte WallFlags(ITile t) => (byte)((t.fullbrightWall() ? 2 : 0) | (t.invisibleWall() ? 8 : 0));

    static byte[] Build(int x0, int y0, int width, int height, Action<BinaryWriter, int, int, ITile> write)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write((ushort)0);
        writer.Write((byte)PacketTypes.TileSendSquare);
        writer.Write((short)x0);
        writer.Write((short)y0);
        writer.Write((byte)width);
        writer.Write((byte)height);
        writer.Write((byte)0);
        for (int x = x0; x < x0 + width; x++)
            for (int y = y0; y < y0 + height; y++)
                write(writer, x, y, Main.tile[x, y]);
        var data = stream.ToArray();
        BitConverter.TryWriteBytes(data.AsSpan(0, 2), (ushort)data.Length);
        return data;
    }

    static void WriteTile(BinaryWriter w, ITile t)
    {
        byte a = 0, b = 0, c = 0;
        if (t.active()) a |= 1;
        if (t.wall > 0) a |= 4;
        if (t.liquid > 0) a |= 8;
        if (t.wire()) a |= 16;
        if (t.halfBrick()) a |= 32;
        if (t.actuator()) a |= 64;
        if (t.inActive()) a |= 128;
        if (t.wire2()) b |= 1;
        if (t.wire3()) b |= 2;
        if (t.active() && t.color() > 0) b |= 4;
        if (t.wall > 0 && t.wallColor() > 0) b |= 8;
        b |= (byte)(t.slope() << 4);
        if (t.wire4()) b |= 128;
        if (t.fullbrightBlock()) c |= 1;
        if (t.fullbrightWall()) c |= 2;
        if (t.invisibleBlock()) c |= 4;
        if (t.invisibleWall()) c |= 8;
        w.Write(a);
        w.Write(b);
        w.Write(c);
        if ((b & 4) != 0) w.Write(t.color());
        if ((b & 8) != 0) w.Write(t.wallColor());
        if (t.active())
        {
            w.Write(t.type);
            if (Main.tileFrameImportant[t.type])
            {
                w.Write(t.frameX);
                w.Write(t.frameY);
            }
        }
        if (t.wall > 0) w.Write(t.wall);
        if (t.liquid > 0)
        {
            w.Write(t.liquid);
            w.Write(t.liquidType());
        }
    }
}
