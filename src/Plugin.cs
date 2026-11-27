using System;
using Terraria;
using TerrariaApi.Server;

namespace MobileDetect;

[ApiVersion(2, 1)]
public sealed class Plugin : TerrariaPlugin
{
    public Plugin(Main game) : base(game) { }

    public override string Name => "MobileDetect";
    public override string Author => "isawicca";
    public override string Description => "Tells phone players from PC players.";
    public override Version Version => new(1, 0);

    public override void Initialize() { }
}
