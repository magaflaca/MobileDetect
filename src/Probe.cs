using System;
using System.Collections.Generic;
using TShockAPI;

namespace MobileDetect;

sealed class Probe
{
    const int SwapMs = 250, TimeoutMs = 1500, RetryMs = 4000, MaxAttempts = 3;

    readonly TSPlayer player;
    readonly HashSet<(int, int)> shown = [];
    int attempts, index, x0, y0;
    int[] spots = [];
    bool pending;
    DateTime due, shownAt, startedAt;

    public Probe(TSPlayer player, int delayMs)
    {
        this.player = player;
        due = DateTime.UtcNow.AddMilliseconds(delayMs);
    }

    public bool? IsMobile { get; private set; }

    public void Update()
    {
        if (IsMobile != null || !player.Active)
            return;
        var now = DateTime.UtcNow;
        if (!pending)
        {
            if (now >= due)
                Start();
            return;
        }
        if (index + 1 < spots.Length && (now - shownAt).TotalMilliseconds >= SwapMs)
        {
            Hide();
            Show(spots[++index]);
            return;
        }
        if ((now - startedAt).TotalMilliseconds < TimeoutMs)
            return;
        Hide();
        if (++attempts >= MaxAttempts)
            Finish(false);
        else
            due = now.AddMilliseconds(RetryMs);
    }

    public bool OnSignRead(int x, int y)
    {
        if (!shown.Contains((x, y)))
            return false;
        if (pending)
            Hide();
        if (IsMobile == null)
            Finish(true);
        return true;
    }

    void Start()
    {
        var p = player.TPlayer;
        int tx = (int)(p.Center.X / 16f);
        y0 = (int)(p.Center.Y / 16f) - 1;
        spots = attempts % 2 == 0 ? [tx - 1, tx] : [tx, tx - 1];
        index = 0;
        startedAt = DateTime.UtcNow;
        Show(spots[0]);
    }

    void Show(int x)
    {
        x0 = x;
        pending = true;
        shownAt = DateTime.UtcNow;
        shown.Add((x0, y0));
        player.SendRawData(TilePacket.Sign(x0, y0));
    }

    void Hide()
    {
        pending = false;
        player.SendRawData(TilePacket.Restore(x0, y0, 2, 2));
    }

    void Finish(bool mobile)
    {
        IsMobile = mobile;
        TShock.Log.ConsoleInfo($"[MobileDetect] {player.Name}: {(mobile ? "mobile" : "pc")}");
    }
}
