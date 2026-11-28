using System;
using TShockAPI;

namespace MobileDetect;

static class AckPacket
{
    public const PacketTypes Id = (PacketTypes)165;

    public static byte[] Build(int value)
    {
        Span<byte> body = stackalloc byte[5];
        int length = 0;
        uint v = (uint)value;
        while (v >= 0x80)
        {
            body[length++] = (byte)(v | 0x80);
            v >>= 7;
        }
        body[length++] = (byte)v;
        var data = new byte[3 + length];
        BitConverter.TryWriteBytes(data.AsSpan(0, 2), (ushort)data.Length);
        data[2] = (byte)Id;
        body[..length].CopyTo(data.AsSpan(3));
        return data;
    }

    public static bool TryRead(byte[] buffer, int index, int length, out int value)
    {
        value = 0;
        for (int i = 0, shift = 0; i < length && i < 5; i++, shift += 7)
        {
            byte b = buffer[index + i];
            value |= (b & 0x7F) << shift;
            if ((b & 0x80) == 0)
                return true;
        }
        return false;
    }
}
