using System;
using System.IO;
using Terraria;
using TShockAPI;

namespace MobileDetect;

static class TilePacket
{
    const ushort SignTile = 55;

    public static byte[] Sign(int x0, int y0) => Build(x0, y0, 2, 2, (w, x, y, _) =>
    {
        w.Write((byte)1);
        w.Write((byte)0);
        w.Write((byte)0);
        w.Write(SignTile);
        w.Write((short)((x - x0) * 18));
        w.Write((short)((y - y0) * 18));
    });

    public static byte[] Restore(int x0, int y0, int width, int height) =>
        Build(x0, y0, width, height, (w, _, _, tile) => WriteTile(w, tile));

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
