using System;
using Terraria;

namespace MobileDetect;

sealed class Ping
{
    const int UnknownMs = 300, MaxMs = 1000;

    readonly DateTime[] sent = new DateTime[Main.maxPlayers];
    readonly int[] measured = new int[Main.maxPlayers];

    public int this[int who] => measured[who] > 0 ? Math.Min(measured[who], MaxMs) : UnknownMs;

    public void Start(int who)
    {
        if (who is < 0 or >= Main.maxPlayers)
            return;
        sent[who] = DateTime.UtcNow;
        measured[who] = 0;
    }

    public void Stop(int who)
    {
        if (measured[who] == 0 && sent[who] != default)
            measured[who] = Math.Max(1, (int)(DateTime.UtcNow - sent[who]).TotalMilliseconds);
    }
}
