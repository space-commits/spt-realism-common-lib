# Realism Common Lib

The glue that holds Realism together.

Shared BepInEx client plugin that the other Realism client mods are built on. It holds the common infrastructure: events, game and player state, shared Harmony patches, stat modifier stacks, the input patch pipeline, shared keybinds, and the client side of Realism's item stats.

It has no gameplay of its own, it's purely a dependency for the Realism project and third party modders who want to create mods part of the same ecosystem. Install it with any mod that depends on it. The item stats come from `spt-realism-common-lib-server`; without it every item uses the default values.

This version is for SPT 5.0. It needs no prepatcher: `spt-realism-common-lib-prepatch` is for SPT 4.1 only.

## Building

**Requirements:** the [.NET 10 SDK](https://dotnet.microsoft.com/download) and an SPT 5.0 install that has been started once, so BepInEx has generated `BepInEx\interop`. Rebuild after a game update.

```powershell
dotnet build -c Release
```

Every build creates `spt-realism-common-lib.zip` in this folder. Extract it into the SPT folder.

### Set `SptDir`

`SptDir` is the SPT install folder. The build reads the game, BepInEx and SPT assemblies from it. The default is a folder named `SPT 5` next to the folder that holds this repo. To use another one, put a `SptPath.user.props` file in this repo's folder (it's gitignored) or in the parent folder, where it applies to every Realism repo:

```xml
<Project>
  <PropertyGroup>
    <SptDir>C:\Games\SPT</SptDir>
  </PropertyGroup>
</Project>
```

Other ways, which take priority over the file:
- an `SptDir` environment variable;
- on the command line: `dotnet build -p:SptDir="C:\Games\SPT"`.

### Copy builds into your SPT install (optional)

Add `<DeployToSpt>true</DeployToSpt>` to `SptPath.user.props`, or pass `-p:DeployToSpt=true`, to have the build also copy the DLL into `BepInEx\plugins\Realism`. Close the game first, or the copy fails on the locked file.
