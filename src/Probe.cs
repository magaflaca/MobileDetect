using System;
using TShockAPI;

namespace MobileDetect;

sealed class Probe
{
    const int TimeoutMs = 1500, RetryMs = 4000, MaxAttempts = 3;

    readonly TSPlayer player;
    int attempts, x0, y0;
    bool pending;
    DateTime due, shownAt;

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
                Show();
            return;
        }
        if ((now - shownAt).TotalMilliseconds < TimeoutMs)
            return;
        Hide();
        if (++attempts >= MaxAttempts)
            Finish(false);
        else
            due = now.AddMilliseconds(RetryMs);
    }

    public bool OnSignRead(int x, int y)
    {
        if (!pending || x != x0 || y != y0)
            return false;
        Hide();
        Finish(true);
        return true;
    }

    void Show()
    {
        var p = player.TPlayer;
        x0 = (int)(p.Center.X / 16f) - 1;
        y0 = (int)(p.Center.Y / 16f) - 1;
        pending = true;
        shownAt = DateTime.UtcNow;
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
