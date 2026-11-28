using System;
using System.Linq;
using Terraria;
using TerrariaApi.Server;
using TShockAPI;

namespace MobileDetect;

[ApiVersion(2, 1)]
public sealed class Plugin : TerrariaPlugin
{
    const int ProbeDelayMs = 50;

    readonly Probe[] probes = new Probe[Main.maxPlayers];
    readonly Ping ping = new();

    public Plugin(Main game) : base(game) { }

    public override string Name => "MobileDetect";
    public override string Author => "isawicca";
    public override string Description => "Tells phone players from PC players.";
    public override Version Version => new(1, 0);

    internal static Plugin Instance { get; private set; }

    public override void Initialize()
    {
        Instance = this;
        ServerApi.Hooks.NetGreetPlayer.Register(this, OnGreet);
        ServerApi.Hooks.ServerLeave.Register(this, OnLeave);
        ServerApi.Hooks.NetGetData.Register(this, OnGetData);
        ServerApi.Hooks.NetSendData.Register(this, OnSendData);
        ServerApi.Hooks.GameUpdate.Register(this, OnUpdate);
        Commands.ChatCommands.Add(new Command("mobiledetect.check", OnCommand, "platform"));
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            ServerApi.Hooks.NetGreetPlayer.Deregister(this, OnGreet);
            ServerApi.Hooks.ServerLeave.Deregister(this, OnLeave);
            ServerApi.Hooks.NetGetData.Deregister(this, OnGetData);
            ServerApi.Hooks.NetSendData.Deregister(this, OnSendData);
            ServerApi.Hooks.GameUpdate.Deregister(this, OnUpdate);
            Instance = null;
        }
        base.Dispose(disposing);
    }

    internal Platform Get(TSPlayer player) => probes[player.Index]?.Result ?? Platform.Unknown;

    internal void Recheck(TSPlayer player)
    {
        probes[player.Index]?.Cancel();
        probes[player.Index] = new Probe(player, ping, 0);
    }

    void OnGreet(GreetPlayerEventArgs e) => probes[e.Who] = new Probe(TShock.Players[e.Who], ping, ProbeDelayMs);

    void OnLeave(LeaveEventArgs e) => probes[e.Who] = null;

    void OnSendData(SendDataEventArgs e)
    {
        if (e.MsgId == PacketTypes.ContinueConnecting)
            ping.Start(e.remoteClient);
    }

    void OnGetData(GetDataEventArgs e)
    {
        int who = e.Msg.whoAmI;
        if (e.MsgID == PacketTypes.PlayerInfo)
            ping.Stop(who);
        else if (e.MsgID == AckPacket.Id && probes[who] is { } acked)
        {
            if (AckPacket.TryRead(e.Msg.readBuffer, e.Index, e.Length - 1, out int value) && acked.OnAck(value))
                e.Handled = true;
        }
        else if (e.MsgID == PacketTypes.SignRead && probes[who] is { } probe)
        {
            var data = e.Msg.readBuffer;
            if (probe.OnSignRead(BitConverter.ToInt16(data, e.Index), BitConverter.ToInt16(data, e.Index + 2)))
                e.Handled = true;
        }
    }

    void OnUpdate(EventArgs e)
    {
        foreach (var probe in probes)
            probe?.Update();
    }

    void OnCommand(CommandArgs args)
    {
        if (args.Parameters is ["recheck", var name])
        {
            var found = TSPlayer.FindByNameOrID(name);
            if (found.Count != 1)
            {
                args.Player.SendErrorMessage("Player not found.");
                return;
            }
            Recheck(found[0]);
            args.Player.SendSuccessMessage($"Checking {found[0].Name}.");
            return;
        }
        foreach (var player in TShock.Players.Where(p => p is { Active: true }))
            args.Player.SendInfoMessage($"{player.Name}: {Get(player).ToString().ToLowerInvariant()}");
    }
}
