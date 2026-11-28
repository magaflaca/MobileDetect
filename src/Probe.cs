using System;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using TShockAPI;

namespace MobileDetect;

sealed class Probe
{
    const int ShowMs = 600, LateMs = 3000, RetryMs = 1500, WaitMs = 500, MaxAttempts = 3, AckFrames = 3;

    static int nextToken = 0x4D440000;

    readonly TSPlayer player;
    readonly Ping ping;
    readonly Dictionary<(int, int), DateTime> shown = [];
    List<SignSpot> spots = [];
    SignSpot? current;
    int attempts, phase, index, token, acksLeft;
    DateTime due, shownAt;

    public Probe(TSPlayer player, Ping ping, int delayMs)
    {
        this.player = player;
        this.ping = ping;
        due = DateTime.UtcNow.AddMilliseconds(delayMs);
    }

    public Platform Result { get; private set; }

    public void Update()
    {
        if (Result != Platform.Unknown || !player.Active)
            return;
        var now = DateTime.UtcNow;
        if (current is null)
        {
            if (now >= due && !Start())
                due = now.AddMilliseconds(WaitMs);
            return;
        }
        if ((now - shownAt).TotalMilliseconds >= ping[player.Index] + ShowMs)
            Next();
    }

    public bool OnAck(int value)
    {
        if (current is null || value != token)
            return false;
        if (--acksLeft > 0)
            SendAck();
        else
            Next();
        return true;
    }

    void Next()
    {
        Hide();
        if (++index < spots.Count)
            Show(spots[index]);
        else if (++attempts >= MaxAttempts)
            Finish(Platform.PC);
        else
            due = DateTime.UtcNow.AddMilliseconds(RetryMs);
    }

    public bool OnSignRead(int x, int y)
    {
        if (!shown.TryGetValue((x, y), out var at))
            return false;
        Hide();
        if (Result == Platform.Unknown && (DateTime.UtcNow - at).TotalMilliseconds <= LateMs)
            Finish(Platform.Mobile);
        return true;
    }

    public void Cancel() => Hide();

    bool Start()
    {
        if (!IsIdle(player.TPlayer))
            return false;
        spots = SignSpot.AtFeet(player.TPlayer).ToList();
        if (spots.Count == 0)
            return false;
        int turn = phase++ % spots.Count;
        spots = [.. spots.Skip(turn), .. spots.Take(turn)];
        index = 0;
        Show(spots[0]);
        return true;
    }

    void Show(SignSpot spot)
    {
        current = spot;
        shownAt = DateTime.UtcNow;
        shown[spot.Key] = shownAt;
        player.SendRawData(TilePacket.Sign(spot));
        acksLeft = AckFrames;
        SendAck();
    }

    void SendAck()
    {
        token = nextToken++;
        player.SendRawData(AckPacket.Build(token));
    }

    void Hide()
    {
        if (current is { } spot)
        {
            player.SendRawData(TilePacket.Restore(spot));
            foreach (int id in TilePacket.EntitiesAround(spot))
                player.SendData(PacketTypes.UpdateTileEntity, "", id);
        }
        current = null;
    }

    static bool IsIdle(Player p) =>
        !p.dead && p.velocity.Length() <= 2f && !p.controlUseItem && p.itemAnimation == 0
        && !p.controlLeft && !p.controlRight && !p.controlJump;

    void Finish(Platform platform)
    {
        Result = platform;
        TShock.Log.ConsoleInfo($"[MobileDetect] {player.Name}: {platform.ToString().ToLowerInvariant()}");
        Platforms.Raise(player, platform);
    }
}
