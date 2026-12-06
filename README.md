# MobileDetect

TShock plugin that tells phone players from PC players.

When a player joins, they alone are shown a sign at their feet for a moment. A phone asks the
server for its text on its own; a PC never does.

## Build

```
dotnet build -c Release -p:TShockDir=path/to/tshock
```

Copy `bin/Release/MobileDetect.dll` to `ServerPlugins`.

## Use

```csharp
Platforms.Get(player);      // Unknown, Mobile or PC
Platforms.IsMobile(player);
Platforms.Recheck(player);
Platforms.Detected += (_, e) => { /* e.Player, e.Platform */ };
```

`/platform` lists everyone, `/platform recheck <player>` checks again (`mobiledetect.check`).
